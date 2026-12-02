using System;

namespace Core
{
    public class ResultadoCreacionPedido
    {
        public bool Exitoso { get; }
        public Pedido? Pedido { get; }
        public string MotivoRechazo { get; }

        private ResultadoCreacionPedido(bool exitoso, Pedido? pedido, string motivoRechazo)
        {
            Exitoso = exitoso;
            Pedido = pedido;
            MotivoRechazo = motivoRechazo;
        }

        public static ResultadoCreacionPedido Creado(Pedido pedido)
        {
            if (pedido == null)
                throw new ArgumentNullException(nameof(pedido));

            return new ResultadoCreacionPedido(true, pedido, string.Empty);
        }

        public static ResultadoCreacionPedido Rechazado(string motivoRechazo)
        {
            if (string.IsNullOrWhiteSpace(motivoRechazo))
                throw new ArgumentException("El motivo de rechazo es obligatorio.", nameof(motivoRechazo));

            return new ResultadoCreacionPedido(false, null, motivoRechazo.Trim());
        }
    }
}