using System;

namespace Core
{
    public sealed class ResultadoRendimientoPedido
    {
        public string IdPedido { get; }
        public DateTime FechaCreacion { get; }
        public string DestinoEntrega { get; }
        public decimal MontoTotalVenta { get; }
        public int MinutosTraslado { get; }
        public decimal Rendimiento { get; }

        public ResultadoRendimientoPedido(
            string idPedido,
            DateTime fechaCreacion,
            string destinoEntrega,
            decimal montoTotalVenta,
            int minutosTraslado,
            decimal rendimiento)
        {
            if (string.IsNullOrWhiteSpace(idPedido))
                throw new ArgumentException("El identificador del pedido es obligatorio.", nameof(idPedido));

            if (string.IsNullOrWhiteSpace(destinoEntrega))
                throw new ArgumentException("El destino de entrega es obligatorio.", nameof(destinoEntrega));

            if (montoTotalVenta < 0m)
                throw new ArgumentOutOfRangeException(
                    nameof(montoTotalVenta),
                    "El monto total de venta no puede ser negativo.");

            if (minutosTraslado < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(minutosTraslado),
                    "Los minutos de traslado no pueden ser negativos.");

            IdPedido = idPedido.Trim();
            FechaCreacion = fechaCreacion;
            DestinoEntrega = destinoEntrega.Trim();
            MontoTotalVenta = montoTotalVenta;
            MinutosTraslado = minutosTraslado;
            Rendimiento = rendimiento;
        }
    }
}