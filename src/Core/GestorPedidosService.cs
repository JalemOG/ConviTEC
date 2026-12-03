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
            Func<DateTime>? reloj = null)
        {
            if (string.IsNullOrWhiteSpace(codigoSede))
                throw new ArgumentException("El código de la sede es obligatorio.", nameof(codigoSede));

            _codigoSede = codigoSede.Trim();
            _inventarioLocal = inventarioLocal ?? throw new ArgumentNullException(nameof(inventarioLocal));
            _grafoRutas = grafoRutas;
            _pedidosPendientes = pedidosPendientes ?? new ListaEnlazada<Pedido>();
            _historialPedidos = historialPedidos ?? new ListaEnlazada<Pedido>();
            _reloj = reloj ?? (() => DateTime.UtcNow);
            _correlativo = 0;
            Action? onPedidosModificados = null;
            _onPedidosModificados = onPedidosModificados;
        }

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

            // RF-16 / RF-17: Verificar alcanzabilidad en el grafo antes de confirmar/encolar el pedido
            if (_grafoRutas != null && !_grafoRutas.EsAlcanzable(sedeOrigen, destinoNormalizado))
            {
                return ResultadoCreacionPedido.Rechazado(
                    $"Pedido rechazado: el destino '{destinoNormalizado}' no es alcanzable desde '{sedeOrigen}' (puede estar aislado en el grafo o no existir).");
            }

            // Consolidamos líneas por código de producto usando un arreglo nativo temporal
            // para evitar duplicados dentro del mismo pedido.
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

                string codigoNormalizado = linea.CodigoProducto.Trim().ToUpperInvariant();;

                if (!_inventarioLocal.TryObtenerItem(codigoNormalizado, out ItemInventarioSede? itemInventario) ||
                    itemInventario == null)
                {
                    return ResultadoCreacionPedido.Rechazado(
                        $"El producto con código '{codigoNormalizado}' no existe en el inventario.");
                }

                int indiceExistente = BuscarIndiceItem(itemsConsolidados, cantidadConsolidada, codigoNormalizado);
                if (indiceExistente >= 0)
                {
                    int cantidadAcumulada = itemsConsolidados[indiceExistente].Cantidad + linea.Cantidad;
                    itemsConsolidados[indiceExistente] = new ItemPedido(
                        itemInventario.Producto,
                        cantidadAcumulada,
                        itemInventario.Producto.Precio);
                }
                else
                {
                    itemsConsolidados[cantidadConsolidada] = new ItemPedido(
                        itemInventario.Producto,
                        linea.Cantidad,
                        itemInventario.Producto.Precio);
                    cantidadConsolidada++;
                }
            }

            // En el Sprint 2 aquí entrará la validación de alcanzabilidad en el grafo (RF-16/RF-17)
            // y en el Sprint 3 la coordinación/reserva con sedes remotas vía RabbitMQ (RF-11/RF-13).

            var itemsFinales = new ItemPedido[cantidadConsolidada];
            Array.Copy(itemsConsolidados, itemsFinales, cantidadConsolidada);

            string idPedido = GenerarIdPedido(sedeOrigen);

            var pedido = new Pedido(
                id: idPedido,
                codigoSedeOrigen: sedeOrigen,
                destinoEntrega: solicitud.DestinoEntrega.Trim(),
                items: itemsFinales,
                sedesInvolucradas: new[] { _codigoSede },
                fechaCreacion: _reloj());

            _pedidosPendientes.AgregarAlFinal(pedido);
            _historialPedidos.AgregarAlFinal(pedido);
            _onPedidosModificados?.Invoke();

            return ResultadoCreacionPedido.Creado(pedido);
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

        public bool ConsolidarYDespacharPedido(string idPedido, out string mensajeError)
        {
            mensajeError = string.Empty;

            if (string.IsNullOrWhiteSpace(idPedido))
            {
                mensajeError = "El identificador del pedido es obligatorio.";
                return false;
            }

            string idNormalizado = idPedido.Trim();

            // Buscamos primero en pendientes sin remover hasta validar el descuento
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
            var descontados = new (string Codigo, int Cantidad)[items.Length];
            int cantidadAplicada = 0;

            for (int i = 0; i < items.Length; i++)
            {
                ResultadoDescuentoInventario resultado = _inventarioLocal.DescontarUnidadesConfirmadas(
                    items[i].Producto.Codigo,
                    items[i].Cantidad);

                if (!resultado.Exitoso)
                {
                    // Revertir reservas confirmadas en líneas anteriores de este mismo pedido
                    for (int j = 0; j < cantidadAplicada; j++)
                    {
                        if (_inventarioLocal.TryObtenerItem(descontados[j].Codigo, out ItemInventarioSede? itemRevertir) &&
                            itemRevertir != null)
                        {
                            itemRevertir.AgregarStock(descontados[j].Cantidad);
                            itemRevertir.Reservar(descontados[j].Cantidad);
                        }
                    }

                    mensajeError = resultado.Mensaje;
                    return false;
                }

                descontados[cantidadAplicada] = (resultado.CodigoProducto, resultado.UnidadesDescontadas);
                cantidadAplicada++;
            }

            _pedidosPendientes.RemoverDonde(
                p => string.Equals(p.Id, idNormalizado, StringComparison.OrdinalIgnoreCase),
                out _);

            pedidoObjetivo.CambiarEstado(EstadoPedido.Entregado);
            _onPedidosModificados?.Invoke();
            return true;
        }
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

            while (!PedidosPendientes.EstaVacia)
            {
                // RF-21: Ejecutar nuevamente Dijkstra desde la ubicación actual del camión
                ResultadoDijkstra resultadoDijkstra = dijkstra.CalcularDesde(grafo, estado.UbicacionActual);

                // RF-19: Seleccionar el pedido pendiente alcanzable con menor tiempo de traslado
                ResultadoSeleccionPedido seleccion = SeleccionarPedidoMasCercano(grafo, resultadoDijkstra);

                if (!seleccion.TienePedidoSeleccionado || seleccion.Pedido == null)
                    break;

                Pedido pedidoEntregado = seleccion.Pedido;

                PedidosPendientes.RemoverDonde(
                    p => string.Equals(p.Id, pedidoEntregado.Id, StringComparison.OrdinalIgnoreCase),
                    out _);

                pedidoEntregado.CambiarEstado(EstadoPedido.Entregado);

                // RF-20 y RF-22: Actualizar ubicación al destino visitado y acumular tiempo del tramo
                estado.RegistrarEntrega(pedidoEntregado.DestinoEntrega, seleccion.TiempoTrasladoMinutos);
            }
            // RF-22: Registrar/consolidar el cierre del recorrido al finalizar las entregas
            estado.FinalizarRecorrido();
            return estado;
        }
    
    }
}