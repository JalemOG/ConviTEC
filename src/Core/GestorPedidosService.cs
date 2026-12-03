using System;
using DataStructures;

namespace Core
{
    public class GestorPedidosService
    {
        private readonly string _codigoSede;
        private readonly InventarioLocal _inventarioLocal;
        private readonly GrafoMatrizAdyacencia? _grafoRutas;
        private readonly ListaEnlazada<Pedido> _pedidosPendientes;
        private readonly ListaEnlazada<Pedido> _historialPedidos;
        private readonly Func<DateTime> _reloj;
        private readonly Action? _onPedidosModificados;
        private readonly IPublicadorMensajesReserva? _publicadorReservas;
        private readonly CatalogoGlobalService? _catalogoGlobal;
        private readonly Func<string>? _generadorIdSolicitud;
        private int _correlativo;

        public string CodigoSede => _codigoSede;
        public ListaEnlazada<Pedido> PedidosPendientes => _pedidosPendientes;
        public ListaEnlazada<Pedido> HistorialPedidos => _historialPedidos;

        public GestorPedidosService(
            string codigoSede,
            InventarioLocal inventarioLocal,
            GrafoMatrizAdyacencia? grafoRutas = null,
            ListaEnlazada<Pedido>? pedidosPendientes = null,
            ListaEnlazada<Pedido>? historialPedidos = null,
            Func<DateTime>? reloj = null,
            Action? onPedidosModificados = null,
            IPublicadorMensajesReserva? publicadorReservas = null,
            CatalogoGlobalService? catalogoGlobal = null,
            Func<string>? generadorIdSolicitud = null)
        {
            if (string.IsNullOrWhiteSpace(codigoSede))
                throw new ArgumentException("El código de la sede es obligatorio.", nameof(codigoSede));

            _codigoSede = codigoSede.Trim();
            _inventarioLocal = inventarioLocal ?? throw new ArgumentNullException(nameof(inventarioLocal));
            _grafoRutas = grafoRutas;
            _pedidosPendientes = pedidosPendientes ?? new ListaEnlazada<Pedido>();
            _historialPedidos = historialPedidos ?? new ListaEnlazada<Pedido>();
            _reloj = reloj ?? (() => DateTime.UtcNow);
            _onPedidosModificados = onPedidosModificados;
            _publicadorReservas = publicadorReservas;
            _catalogoGlobal = catalogoGlobal;
            _generadorIdSolicitud = generadorIdSolicitud;
            _correlativo = 0;
        }

        // =========================================================
        // RF-15, RF-16, RF-17, RF-11, RF-03: CREACIÓN Y RESERVAS
        // =========================================================

        public ResultadoCreacionPedido CrearPedido(SolicitudCrearPedido? solicitud)
        {
            if (solicitud == null)
                return ResultadoCreacionPedido.Rechazado("La solicitud del pedido no puede ser nula.");

            if (string.IsNullOrWhiteSpace(solicitud.DestinoEntrega))
                return ResultadoCreacionPedido.Rechazado("Debe indicar un punto geográfico de entrega.");

            if (solicitud.Items.Length == 0)
                return ResultadoCreacionPedido.Rechazado("El pedido debe incluir al menos un producto.");

            string sedeOrigen = string.IsNullOrWhiteSpace(solicitud.CodigoSedeOrigen)
                ? _codigoSede
                : solicitud.CodigoSedeOrigen.Trim();

            string destinoNormalizado = solicitud.DestinoEntrega.Trim();

            // RF-16 / RF-17: Verificar alcanzabilidad en el grafo antes de confirmar/encolar
            if (_grafoRutas != null && !_grafoRutas.EsAlcanzable(sedeOrigen, destinoNormalizado))
            {
                return ResultadoCreacionPedido.Rechazado(
                    $"Pedido rechazado: el destino '{destinoNormalizado}' no es alcanzable desde '{sedeOrigen}' (puede estar aislado en el grafo o no existir).");
            }

            var itemsConsolidados = new ItemPedido[solicitud.Items.Length];
            int cantidadConsolidada = 0;

            for (int i = 0; i < solicitud.Items.Length; i++)
            {
                SolicitudItemPedido? linea = solicitud.Items[i];
                if (linea == null)
                    return ResultadoCreacionPedido.Rechazado("El detalle del pedido contiene una línea nula.");

                if (string.IsNullOrWhiteSpace(linea.CodigoProducto))
                    return ResultadoCreacionPedido.Rechazado("Todos los productos deben tener un código válido.");

                if (linea.Cantidad <= 0)
                    return ResultadoCreacionPedido.Rechazado(
                        $"La cantidad requerida para el producto '{linea.CodigoProducto}' debe ser mayor que cero.");

                string codigoNormalizado = linea.CodigoProducto.Trim().ToUpperInvariant();

                if (!TryResolverProducto(codigoNormalizado, out Producto? productoResuelto) || productoResuelto == null)
                {
                    return ResultadoCreacionPedido.Rechazado(
                        $"El producto con código '{codigoNormalizado}' no existe en el inventario ni en el catálogo global.");
                }

                int indiceExistente = BuscarIndiceItem(itemsConsolidados, cantidadConsolidada, codigoNormalizado);
                if (indiceExistente >= 0)
                {
                    int cantidadAcumulada = itemsConsolidados[indiceExistente].Cantidad + linea.Cantidad;
                    itemsConsolidados[indiceExistente] = new ItemPedido(
                        productoResuelto,
                        cantidadAcumulada,
                        productoResuelto.Precio);
                }
                else
                {
                    itemsConsolidados[cantidadConsolidada] = new ItemPedido(
                        productoResuelto,
                        linea.Cantidad,
                        productoResuelto.Precio);
                    cantidadConsolidada++;
                }
            }

            var itemsFinales = new ItemPedido[cantidadConsolidada];
            Array.Copy(itemsConsolidados, itemsFinales, cantidadConsolidada);

            string idPedido = GenerarIdPedido(sedeOrigen);
            DateTime ahoraUtc = _reloj();

            var sedesRemotas = new string[itemsFinales.Length * 4];
            int cantidadSedesRemotas = 0;

            // Reservar stock local disponible y enviar solicitud de reserva (RF-11) por el faltante
            for (int i = 0; i < itemsFinales.Length; i++)
            {
                ItemPedido lineaFinal = itemsFinales[i];
                string codigoProd = lineaFinal.Producto.Codigo.Trim().ToUpperInvariant();
                int requerida = lineaFinal.Cantidad;
                int faltante = requerida;

                if (_inventarioLocal.TryObtenerItem(codigoProd, out ItemInventarioSede? itemLocal) && itemLocal != null)
                {
                    int libreLocal = itemLocal.CantidadDisponible - itemLocal.CantidadReservada;
                    int aReservarLocal = libreLocal > 0
                        ? (libreLocal >= requerida ? requerida : libreLocal)
                        : 0;

                    if (aReservarLocal > 0 && itemLocal.Reservar(aReservarLocal))
                    {
                        faltante = requerida - aReservarLocal;
                    }
                }

                if (faltante > 0)
                {
                    PublicarSolicitudesParaFaltante(
                        idPedido: idPedido,
                        sedeOrigen: sedeOrigen,
                        destinoEntrega: destinoNormalizado,
                        codigoProducto: codigoProd,
                        cantidadFaltante: faltante,
                        fechaUtc: ahoraUtc,
                        sedesRemotas: sedesRemotas,
                        cantidadSedesRemotas: ref cantidadSedesRemotas);
                }
            }

            string[] sedesInvolucradas = ConstruirArregloSedesInvolucradas(
                _codigoSede,
                sedesRemotas,
                cantidadSedesRemotas);

            var pedido = new Pedido(
                id: idPedido,
                codigoSedeOrigen: sedeOrigen,
                destinoEntrega: destinoNormalizado,
                items: itemsFinales,
                sedesInvolucradas: sedesInvolucradas,
                fechaCreacion: ahoraUtc);

            _pedidosPendientes.AgregarAlFinal(pedido);
            _historialPedidos.AgregarAlFinal(pedido);
            _onPedidosModificados?.Invoke();

            return ResultadoCreacionPedido.Creado(pedido);
        }

        // =========================================================
        // RF-10 & RF-03: CONSOLIDAR Y DESPACHAR PEDIDO
        // =========================================================

        public bool ConsolidarYDespacharPedido(string idPedido, out string mensajeError)
        {
            mensajeError = string.Empty;

            if (string.IsNullOrWhiteSpace(idPedido))
            {
                mensajeError = "El identificador del pedido es obligatorio.";
                return false;
            }

            string idNormalizado = idPedido.Trim();

            Pedido[] pendientesActuales = _pedidosPendientes.ToArray();
            Pedido? pedidoObjetivo = null;

            for (int i = 0; i < pendientesActuales.Length; i++)
            {
                if (string.Equals(pendientesActuales[i].Id, idNormalizado, StringComparison.OrdinalIgnoreCase))
                {
                    pedidoObjetivo = pendientesActuales[i];
                    break;
                }
            }

            if (pedidoObjetivo == null)
            {
                mensajeError = $"No se encontró un pedido pendiente con ID '{idNormalizado}'.";
                return false;
            }

            if (pedidoObjetivo.Estado == EstadoPedido.Entregado || pedidoObjetivo.Estado == EstadoPedido.Cancelado)
            {
                mensajeError = $"El pedido '{idNormalizado}' ya se encuentra en estado {pedidoObjetivo.Estado}.";
                return false;
            }

            ItemPedido[] items = pedidoObjetivo.Items;
            for (int i = 0; i < items.Length; i++)
            {
                ResultadoDescuentoInventario resultado = _inventarioLocal.DescontarUnidadesConfirmadas(
                    items[i].Producto.Codigo,
                    items[i].Cantidad);

                if (!resultado.Exitoso)
                {
                    mensajeError = resultado.Mensaje;
                    return false;
                }
            }

            _pedidosPendientes.RemoverDonde(
                p => string.Equals(p.Id, idNormalizado, StringComparison.OrdinalIgnoreCase),
                out _);

            pedidoObjetivo.CambiarEstado(EstadoPedido.Entregado);
            _onPedidosModificados?.Invoke();

            return true;
        }

        // =========================================================
        // RF-19, RF-20, RF-21 & RF-22: RUTAS Y ENTREGAS CON DIJKSTRA
        // =========================================================

        public ResultadoSeleccionPedido SeleccionarPedidoMasCercano(ResultadoDijkstra resultadoDijkstra)
        {
            if (_grafoRutas == null)
                return ResultadoSeleccionPedido.SinPedidoAlcanzable(
                    "No hay un grafo de rutas configurado en el servicio de pedidos.");

            return SeleccionarPedidoMasCercano(_grafoRutas, resultadoDijkstra);
        }

        public ResultadoSeleccionPedido SeleccionarPedidoMasCercano(
            GrafoMatrizAdyacencia grafo,
            ResultadoDijkstra resultadoDijkstra)
        {
            if (grafo == null)
                throw new ArgumentNullException(nameof(grafo));

            if (resultadoDijkstra == null)
                throw new ArgumentNullException(nameof(resultadoDijkstra));

            Pedido[] pendientes = _pedidosPendientes.ToArray();
            if (pendientes.Length == 0)
                return ResultadoSeleccionPedido.SinPedidoAlcanzable(
                    "No hay pedidos pendientes por entregar.");

            int[] indicesDestinos = new int[pendientes.Length];
            for (int i = 0; i < pendientes.Length; i++)
            {
                indicesDestinos[i] = grafo.ObtenerIndiceVertice(pendientes[i].DestinoEntrega);
            }

            int indiceMasCercano = resultadoDijkstra.ObtenerIndiceDestinoMasCercano(indicesDestinos);
            if (indiceMasCercano == -1)
                return ResultadoSeleccionPedido.SinPedidoAlcanzable(
                    "Ningún pedido pendiente tiene un destino alcanzable desde la ubicación actual.");

            for (int i = 0; i < pendientes.Length; i++)
            {
                if (indicesDestinos[i] == indiceMasCercano)
                {
                    int tiempoTrasladoMinutos = resultadoDijkstra.ObtenerDistancia(indiceMasCercano);
                    return ResultadoSeleccionPedido.Seleccionado(pendientes[i], tiempoTrasladoMinutos);
                }
            }

            return ResultadoSeleccionPedido.SinPedidoAlcanzable(
                "No fue posible asociar el destino más cercano a un pedido pendiente.");
        }

        public void ActualizarUbicacionTrasEntrega(
            EstadoRecorridoEntrega estadoRecorrido,
            Pedido pedidoEntregado)
        {
            if (estadoRecorrido == null)
                throw new ArgumentNullException(nameof(estadoRecorrido));

            if (pedidoEntregado == null)
                throw new ArgumentNullException(nameof(pedidoEntregado));

            estadoRecorrido.ActualizarUbicacion(pedidoEntregado.DestinoEntrega);
        }

        public EstadoRecorridoEntrega EjecutarRecorridoPendientes(
            GrafoMatrizAdyacencia grafo,
            Dijkstra dijkstra)
        {
            if (grafo == null)
                throw new ArgumentNullException(nameof(grafo));

            if (dijkstra == null)
                throw new ArgumentNullException(nameof(dijkstra));

            var estado = new EstadoRecorridoEntrega(_codigoSede);

            while (!_pedidosPendientes.EstaVacia)
            {
                ResultadoDijkstra resultadoDijkstra = dijkstra.CalcularDesde(grafo, estado.UbicacionActual);
                ResultadoSeleccionPedido seleccion = SeleccionarPedidoMasCercano(grafo, resultadoDijkstra);

                if (!seleccion.TienePedidoSeleccionado || seleccion.Pedido == null)
                    break;

                Pedido pedidoEntregado = seleccion.Pedido;

                _pedidosPendientes.RemoverDonde(
                    p => string.Equals(p.Id, pedidoEntregado.Id, StringComparison.OrdinalIgnoreCase),
                    out _);

                pedidoEntregado.RegistrarEntrega(seleccion.TiempoTrasladoMinutos);
                estado.RegistrarEntrega(pedidoEntregado.DestinoEntrega, seleccion.TiempoTrasladoMinutos);
            }

            estado.FinalizarRecorrido();
            _onPedidosModificados?.Invoke();
            return estado;
        }

        // =========================================================
        // MÉTODOS PRIVADOS DE APOYO
        // =========================================================

        private bool TryResolverProducto(string codigoNormalizado, out Producto? producto)
        {
            if (_inventarioLocal.TryObtenerItem(codigoNormalizado, out ItemInventarioSede? itemLocal) &&
                itemLocal != null)
            {
                producto = itemLocal.Producto;
                return true;
            }

            if (_catalogoGlobal != null)
            {
                ResumenCatalogoGlobalDto[] catalogo = _catalogoGlobal.ObtenerCatalogoGlobal();
                for (int i = 0; i < catalogo.Length; i++)
                {
                    ResumenCatalogoGlobalDto entry = catalogo[i];
                    if (string.Equals(entry.CodigoProducto, codigoNormalizado, StringComparison.OrdinalIgnoreCase))
                    {
                        producto = new Producto(
                            codigo: entry.CodigoProducto,
                            nombre: entry.NombreProducto,
                            descripcion: entry.Descripcion,
                            categoria: entry.Categoria,
                            precio: entry.PrecioUnitario);
                        return true;
                    }
                }
            }

            producto = null;
            return false;
        }

        private void PublicarSolicitudesParaFaltante(
            string idPedido,
            string sedeOrigen,
            string destinoEntrega,
            string codigoProducto,
            int cantidadFaltante,
            DateTime fechaUtc,
            string[] sedesRemotas,
            ref int cantidadSedesRemotas)
        {
            if (_publicadorReservas == null || _catalogoGlobal == null)
                return;

            ResumenCatalogoGlobalDto[] catalogo = _catalogoGlobal.ObtenerCatalogoGlobal();
            for (int i = 0; i < catalogo.Length; i++)
            {
                ResumenCatalogoGlobalDto entry = catalogo[i];
                if (!string.Equals(entry.CodigoProducto, codigoProducto, StringComparison.OrdinalIgnoreCase))
                    continue;

                DisponibilidadSedeDto[] sedes = entry.DisponibilidadPorSede;
                for (int j = 0; j < sedes.Length && cantidadFaltante > 0; j++)
                {
                    DisponibilidadSedeDto disp = sedes[j];
                    if (string.Equals(disp.CodigoSede, _codigoSede, StringComparison.OrdinalIgnoreCase))
                        continue;

                    int disponibleRemoto = disp.UnidadesDisponibles - disp.UnidadesReservadas;
                    if (disponibleRemoto <= 0)
                        continue;

                    int aSolicitar = disponibleRemoto >= cantidadFaltante
                        ? cantidadFaltante
                        : disponibleRemoto;

                    string idSolicitud = _generadorIdSolicitud != null
                        ? _generadorIdSolicitud()
                        : $"RES-{idPedido}-{codigoProducto}-{disp.CodigoSede}-{j + 1}";

                    var dto = new SolicitudReservaRemotaDto(
                        idSolicitudReserva: idSolicitud,
                        idPedido: idPedido,
                        codigoSedeSolicitante: sedeOrigen,
                        codigoSedeDestino: disp.CodigoSede,
                        codigoProducto: codigoProducto,
                        cantidadSolicitada: aSolicitar,
                        destinoEntrega: destinoEntrega,
                        fechaSolicitudUtc: fechaUtc);

                    _publicadorReservas.PublicarSolicitudReserva(dto);

                    if (!ExisteTexto(sedesRemotas, cantidadSedesRemotas, disp.CodigoSede))
                    {
                        sedesRemotas[cantidadSedesRemotas] = disp.CodigoSede;
                        cantidadSedesRemotas++;
                    }

                    cantidadFaltante -= aSolicitar;
                }

                break;
            }
        }

        private string GenerarIdPedido(string sedeOrigen)
        {
            _correlativo++;
            string prefijoSede = sedeOrigen.Length >= 3
                ? sedeOrigen.Substring(0, 3).ToUpperInvariant()
                : sedeOrigen.ToUpperInvariant();

            return $"{prefijoSede}-{_reloj():yyyyMMdd}-{_correlativo:D4}";
        }

        private static int BuscarIndiceItem(ItemPedido[] items, int cantidad, string codigoProducto)
        {
            for (int i = 0; i < cantidad; i++)
            {
                if (string.Equals(items[i].Producto.Codigo, codigoProducto, StringComparison.OrdinalIgnoreCase))
                    return i;
            }

            return -1;
        }

        private static string[] ConstruirArregloSedesInvolucradas(
            string sedeLocal,
            string[] sedesRemotas,
            int cantidadRemotas)
        {
            var resultado = new string[1 + cantidadRemotas];
            resultado[0] = sedeLocal;
            for (int i = 0; i < cantidadRemotas; i++)
            {
                resultado[i + 1] = sedesRemotas[i];
            }
            return resultado;
        }

        private static bool ExisteTexto(string[] arreglo, int cantidad, string valor)
        {
            for (int i = 0; i < cantidad; i++)
            {
                if (string.Equals(arreglo[i], valor, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }
}