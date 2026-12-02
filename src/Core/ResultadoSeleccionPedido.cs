using System;

namespace Core
{
    public sealed class ResultadoSeleccionPedido
    {
        public bool TienePedidoSeleccionado { get; }
        public Pedido? Pedido { get; }
        public int TiempoTrasladoMinutos { get; }
        public string Motivo { get; }

        private ResultadoSeleccionPedido(
            bool tienePedidoSeleccionado,
            Pedido? pedido,
            int tiempoTrasladoMinutos,
            string motivo)
        {
            TienePedidoSeleccionado = tienePedidoSeleccionado;
            Pedido = pedido;
            TiempoTrasladoMinutos = tiempoTrasladoMinutos;
            Motivo = motivo;
        }

        public static ResultadoSeleccionPedido Seleccionado(Pedido pedido, int tiempoTrasladoMinutos)
        {
            if (pedido == null)
                throw new ArgumentNullException(nameof(pedido));

            if (tiempoTrasladoMinutos < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(tiempoTrasladoMinutos),
                    "El tiempo de traslado no puede ser negativo.");

            return new ResultadoSeleccionPedido(
                tienePedidoSeleccionado: true,
                pedido: pedido,
                tiempoTrasladoMinutos: tiempoTrasladoMinutos,
                motivo: string.Empty);
        }

        public static ResultadoSeleccionPedido SinPedidoAlcanzable(string motivo)
        {
            if (string.IsNullOrWhiteSpace(motivo))
                throw new ArgumentException("El motivo es obligatorio.", nameof(motivo));

            return new ResultadoSeleccionPedido(
                tienePedidoSeleccionado: false,
                pedido: null,
                tiempoTrasladoMinutos: 0,
                motivo: motivo.Trim());
        }
    }
}