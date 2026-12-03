using System;
using DataStructures;

namespace Core
{
    public sealed class DatosReconstruccionInventarioItem
    {
        public string CodigoProducto { get; }
        public string Nombre { get; }
        public string Descripcion { get; }
        public string Categoria { get; }
        public decimal Precio { get; }
        public int CantidadDisponible { get; }
        public int CantidadReservada { get; }

        public DatosReconstruccionInventarioItem(
            string codigoProducto,
            string nombre,
            string descripcion,
            string categoria,
            decimal precio,
            int cantidadDisponible,
            int cantidadReservada)
        {
            CodigoProducto = codigoProducto;
            Nombre = nombre;
            Descripcion = descripcion;
            Categoria = categoria;
            Precio = precio;
            CantidadDisponible = cantidadDisponible;
            CantidadReservada = cantidadReservada;
        }
    }

    public sealed class DatosReconstruccionLinea
    {
        public string CodigoProducto { get; }
        public string Nombre { get; }
        public string Descripcion { get; }
        public string Categoria { get; }
        public int Cantidad { get; }
        public decimal PrecioUnitario { get; }

        public DatosReconstruccionLinea(
            string codigoProducto,
            string nombre,
            string descripcion,
            string categoria,
            int cantidad,
            decimal precioUnitario)
        {
            CodigoProducto = codigoProducto;
            Nombre = nombre;
            Descripcion = descripcion;
            Categoria = categoria;
            Cantidad = cantidad;
            PrecioUnitario = precioUnitario;
        }
    }

    public sealed class DatosReconstruccionPedido
    {
        public string IdPedido { get; }
        public DateTime FechaCreacion { get; }
        public string CodigoSedeOrigen { get; }
        public string DestinoEntrega { get; }
        public string EstadoPedido { get; }
        public int? MinutosTraslado { get; }
        public string[] SedesInvolucradas { get; }
        public DatosReconstruccionLinea[] Items { get; }

        public DatosReconstruccionPedido(
            string idPedido,
            DateTime fechaCreacion,
            string codigoSedeOrigen,
            string destinoEntrega,
            string estadoPedido,
            int? minutosTraslado,
            string[]? sedesInvolucradas,
            DatosReconstruccionLinea[]? items)
        {
            IdPedido = idPedido;
            FechaCreacion = fechaCreacion;
            CodigoSedeOrigen = codigoSedeOrigen;
            DestinoEntrega = destinoEntrega;
            EstadoPedido = estadoPedido;
            MinutosTraslado = minutosTraslado;
            SedesInvolucradas = sedesInvolucradas ?? Array.Empty<string>();
            Items = items ?? Array.Empty<DatosReconstruccionLinea>();
        }
    }

    public sealed class DatosReconstruccionVenta
    {
        public string IdVenta { get; }
        public string IdPedido { get; }
        public DateTime FechaTransaccion { get; }
        public string CodigoSede { get; }
        public string DestinoEntrega { get; }
        public int MinutosTraslado { get; }
        public decimal MontoTotal { get; }
        public DatosReconstruccionLinea[] Items { get; }

        public DatosReconstruccionVenta(
            string idVenta,
            string idPedido,
            DateTime fechaTransaccion,
            string codigoSede,
            string destinoEntrega,
            int minutosTraslado,
            decimal montoTotal,
            DatosReconstruccionLinea[]? items)
        {
            IdVenta = idVenta;
            IdPedido = idPedido;
            FechaTransaccion = fechaTransaccion;
            CodigoSede = codigoSede;
            DestinoEntrega = destinoEntrega;
            MinutosTraslado = minutosTraslado;
            MontoTotal = montoTotal;
            Items = items ?? Array.Empty<DatosReconstruccionLinea>();
        }
    }

    public sealed class ReconstructorSedeService
    {
        public EstadoSedeReconstruido Reconstruir(
            string codigoSede,
            DatosReconstruccionInventarioItem[]? inventarioDatos,
            DatosReconstruccionPedido[]? pedidosDatos,
            DatosReconstruccionVenta[]? ventasDatos)
        {
            if (string.IsNullOrWhiteSpace(codigoSede))
                throw new ArgumentException("El código de la sede es obligatorio.", nameof(codigoSede));

            string sedeNormalizada = codigoSede.Trim();
            var inventarioLocal = new InventarioLocal(sedeNormalizada);
            var historialPedidos = new ListaEnlazada<Pedido>();
            var pedidosPendientes = new ListaEnlazada<Pedido>();
            var ventasRegistradas = new ListaEnlazada<VentaRegistrada>();

            ReconstruirInventario(sedeNormalizada, inventarioLocal, inventarioDatos);
            ReconstruirPedidos(sedeNormalizada, historialPedidos, pedidosPendientes, pedidosDatos);
            ReconstruirVentas(sedeNormalizada, ventasRegistradas, ventasDatos);

            return new EstadoSedeReconstruido(
                codigoSede: sedeNormalizada,
                inventarioLocal: inventarioLocal,
                historialPedidos: historialPedidos,
                pedidosPendientes: pedidosPendientes,
                ventas: ventasRegistradas);
        }

        private static void ReconstruirInventario(
            string codigoSede,
            InventarioLocal inventarioLocal,
            DatosReconstruccionInventarioItem[]? inventarioDatos)
        {
            if (inventarioDatos == null || inventarioDatos.Length == 0)
                return;

            for (int i = 0; i < inventarioDatos.Length; i++)
            {
                DatosReconstruccionInventarioItem? dato = inventarioDatos[i];
                if (dato == null)
                    throw new ArgumentException($"El elemento de inventario en la posición {i} es nulo.");

                if (inventarioLocal.TryObtenerItem(dato.CodigoProducto, out _))
                    throw new InvalidOperationException(
                        $"Código de producto duplicado en inventario de la sede '{codigoSede}': '{dato.CodigoProducto}'.");

                var producto = new Producto(
                    codigo: dato.CodigoProducto,
                    nombre: dato.Nombre,
                    descripcion: dato.Descripcion,
                    categoria: dato.Categoria,
                    precio: dato.Precio);

                var item = new ItemInventarioSede(
                    codigoSede: codigoSede,
                    producto: producto,
                    cantidadInicial: dato.CantidadDisponible);

                if (dato.CantidadReservada > 0)
                {
                    if (!item.Reservar(dato.CantidadReservada))
                    {
                        throw new InvalidOperationException(
                            $"No se pudieron restaurar {dato.CantidadReservada} unidades reservadas para '{dato.CodigoProducto}' en '{codigoSede}'.");
                    }
                }

                inventarioLocal.EstablecerItem(item);
            }
        }

        private static void ReconstruirPedidos(
            string codigoSede,
            ListaEnlazada<Pedido> historialPedidos,
            ListaEnlazada<Pedido> pedidosPendientes,
            DatosReconstruccionPedido[]? pedidosDatos)
        {
            if (pedidosDatos == null || pedidosDatos.Length == 0)
                return;

            var idsVistos = new string[pedidosDatos.Length];
            int cantidadIds = 0;

            for (int i = 0; i < pedidosDatos.Length; i++)
            {
                DatosReconstruccionPedido? dato = pedidosDatos[i];
                if (dato == null)
                    throw new ArgumentException($"El pedido en la posición {i} es nulo.");

                string idNormalizado = dato.IdPedido?.Trim() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(idNormalizado))
                    throw new ArgumentException($"El pedido en la posición {i} no tiene IdPedido válido.");

                if (ExisteTexto(idsVistos, cantidadIds, idNormalizado))
                    throw new InvalidOperationException(
                        $"Pedido duplicado '{idNormalizado}' al reconstruir la sede '{codigoSede}'.");

                idsVistos[cantidadIds++] = idNormalizado;

                if (!Enum.TryParse<EstadoPedido>(dato.EstadoPedido?.Trim(), ignoreCase: true, out EstadoPedido estado))
                    throw new FormatException(
                        $"Estado de pedido inválido '{dato.EstadoPedido}' en el pedido '{idNormalizado}'.");

                ItemPedido[] items = ConvertirLineasPedido(dato.Items, idNormalizado);

                string sedeOrigen = string.IsNullOrWhiteSpace(dato.CodigoSedeOrigen)
                    ? codigoSede
                    : dato.CodigoSedeOrigen.Trim();

                string[] sedes = dato.SedesInvolucradas.Length > 0
                    ? dato.SedesInvolucradas
                    : new[] { sedeOrigen };

                var pedido = new Pedido(
                    id: idNormalizado,
                    codigoSedeOrigen: sedeOrigen,
                    destinoEntrega: dato.DestinoEntrega,
                    items: items,
                    sedesInvolucradas: sedes,
                    fechaCreacion: dato.FechaCreacion);

                if (dato.MinutosTraslado.HasValue)
                {
                    pedido.RegistrarEntrega(dato.MinutosTraslado.Value);
                }

                pedido.CambiarEstado(estado);

                historialPedidos.AgregarAlFinal(pedido);
                if (estado == EstadoPedido.Pendiente)
                {
                    pedidosPendientes.AgregarAlFinal(pedido);
                }
            }
        }

        private static void ReconstruirVentas(
            string codigoSede,
            ListaEnlazada<VentaRegistrada> ventasRegistradas,
            DatosReconstruccionVenta[]? ventasDatos)
        {
            if (ventasDatos == null || ventasDatos.Length == 0)
                return;

            var idsVistos = new string[ventasDatos.Length];
            int cantidadIds = 0;

            for (int i = 0; i < ventasDatos.Length; i++)
            {
                DatosReconstruccionVenta? dato = ventasDatos[i];
                if (dato == null)
                    throw new ArgumentException($"La venta en la posición {i} es nula.");

                string idVentaNormalizado = dato.IdVenta?.Trim() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(idVentaNormalizado))
                    throw new ArgumentException($"La venta en la posición {i} no tiene IdVenta válido.");

                if (ExisteTexto(idsVistos, cantidadIds, idVentaNormalizado))
                    throw new InvalidOperationException(
                        $"Venta duplicada '{idVentaNormalizado}' al reconstruir la sede '{codigoSede}'.");

                idsVistos[cantidadIds++] = idVentaNormalizado;

                if (dato.Items == null || dato.Items.Length == 0)
                    throw new ArgumentException($"La venta '{idVentaNormalizado}' debe contener al menos un ítem.");

                var lineas = new LineaVentaRegistrada[dato.Items.Length];
                for (int j = 0; j < dato.Items.Length; j++)
                {
                    DatosReconstruccionLinea? l = dato.Items[j];
                    if (l == null)
                        throw new ArgumentException($"El ítem {j} de la venta '{idVentaNormalizado}' es nulo.");

                    lineas[j] = new LineaVentaRegistrada(
                        codigoProducto: l.CodigoProducto,
                        nombreProducto: l.Nombre,
                        descripcion: l.Descripcion,
                        categoria: l.Categoria,
                        cantidad: l.Cantidad,
                        precioUnitario: l.PrecioUnitario);
                }

                string sedeVenta = string.IsNullOrWhiteSpace(dato.CodigoSede)
                    ? codigoSede
                    : dato.CodigoSede.Trim();

                var venta = new VentaRegistrada(
                    idVenta: idVentaNormalizado,
                    idPedido: dato.IdPedido,
                    fechaTransaccion: dato.FechaTransaccion,
                    codigoSede: sedeVenta,
                    destinoEntrega: dato.DestinoEntrega,
                    minutosTraslado: dato.MinutosTraslado,
                    montoTotal: dato.MontoTotal,
                    items: lineas);

                ventasRegistradas.AgregarAlFinal(venta);
            }
        }

        private static ItemPedido[] ConvertirLineasPedido(DatosReconstruccionLinea[]? lineas, string idPedido)
        {
            if (lineas == null || lineas.Length == 0)
                throw new ArgumentException($"El pedido '{idPedido}' debe contener al menos un ítem.");

            var items = new ItemPedido[lineas.Length];
            for (int i = 0; i < lineas.Length; i++)
            {
                DatosReconstruccionLinea? linea = lineas[i];
                if (linea == null)
                    throw new ArgumentException($"La línea {i} del pedido '{idPedido}' es nula.");

                var producto = new Producto(
                    codigo: linea.CodigoProducto,
                    nombre: linea.Nombre,
                    descripcion: linea.Descripcion,
                    categoria: linea.Categoria,
                    precio: linea.PrecioUnitario);

                items[i] = new ItemPedido(
                    producto: producto,
                    cantidad: linea.Cantidad,
                    precioUnitario: linea.PrecioUnitario);
            }

            return items;
        }

        private static bool ExisteTexto(string[] arreglo, int cantidad, string valorBuscado)
        {
            for (int i = 0; i < cantidad; i++)
            {
                if (string.Equals(arreglo[i], valorBuscado, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }
    }
}