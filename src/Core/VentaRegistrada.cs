using System;

namespace Core
{
    public sealed class LineaVentaRegistrada
    {
        public string CodigoProducto { get; }
        public string NombreProducto { get; }
        public string Descripcion { get; }
        public string Categoria { get; }
        public int Cantidad { get; }
        public decimal PrecioUnitario { get; }
        public decimal Subtotal => Cantidad * PrecioUnitario;

        public LineaVentaRegistrada(
            string codigoProducto,
            string nombreProducto,
            string descripcion,
            string categoria,
            int cantidad,
            decimal precioUnitario)
        {
            if (string.IsNullOrWhiteSpace(codigoProducto))
                throw new ArgumentException("El código del producto es obligatorio.", nameof(codigoProducto));

            if (string.IsNullOrWhiteSpace(nombreProducto))
                throw new ArgumentException("El nombre del producto es obligatorio.", nameof(nombreProducto));

            if (cantidad <= 0)
                throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad vendida debe ser mayor que cero.");

            if (precioUnitario < 0m)
                throw new ArgumentOutOfRangeException(nameof(precioUnitario), "El precio unitario no puede ser negativo.");

            CodigoProducto = codigoProducto.Trim();
            NombreProducto = nombreProducto.Trim();
            Descripcion = descripcion?.Trim() ?? string.Empty;
            Categoria = categoria?.Trim() ?? string.Empty;
            Cantidad = cantidad;
            PrecioUnitario = precioUnitario;
        }
    }

    public sealed class VentaRegistrada
    {
        private readonly LineaVentaRegistrada[] _items;

        public string IdVenta { get; }
        public string IdPedido { get; }
        public DateTime FechaTransaccion { get; }
        public string CodigoSede { get; }
        public string DestinoEntrega { get; }
        public int MinutosTraslado { get; }
        public decimal MontoTotal { get; }
        public LineaVentaRegistrada[] Items => _items;

        public VentaRegistrada(
            string idVenta,
            string idPedido,
            DateTime fechaTransaccion,
            string codigoSede,
            string destinoEntrega,
            int minutosTraslado,
            decimal montoTotal,
            LineaVentaRegistrada[] items)
        {
            if (string.IsNullOrWhiteSpace(idVenta))
                throw new ArgumentException("El identificador de la venta es obligatorio.", nameof(idVenta));

            if (string.IsNullOrWhiteSpace(idPedido))
                throw new ArgumentException("El identificador del pedido asociado es obligatorio.", nameof(idPedido));

            if (string.IsNullOrWhiteSpace(codigoSede))
                throw new ArgumentException("El código de la sede es obligatorio.", nameof(codigoSede));

            if (string.IsNullOrWhiteSpace(destinoEntrega))
                throw new ArgumentException("El destino de entrega es obligatorio.", nameof(destinoEntrega));

            if (minutosTraslado < 0)
                throw new ArgumentOutOfRangeException(nameof(minutosTraslado), "Los minutos de traslado no pueden ser negativos.");

            if (montoTotal < 0m)
                throw new ArgumentOutOfRangeException(nameof(montoTotal), "El monto total no puede ser negativo.");

            if (items == null || items.Length == 0)
                throw new ArgumentException("La venta debe contener al menos un ítem.", nameof(items));

            IdVenta = idVenta.Trim();
            IdPedido = idPedido.Trim();
            FechaTransaccion = fechaTransaccion;
            CodigoSede = codigoSede.Trim();
            DestinoEntrega = destinoEntrega.Trim();
            MinutosTraslado = minutosTraslado;
            MontoTotal = montoTotal;

            _items = new LineaVentaRegistrada[items.Length];
            Array.Copy(items, _items, items.Length);
        }
    }
}