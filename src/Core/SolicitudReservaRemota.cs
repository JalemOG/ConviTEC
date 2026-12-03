using System;

namespace Core
{
    public sealed class SolicitudReservaRemotaDto
    {
        public string IdSolicitudReserva { get; }
        public string IdPedido { get; }
        public string CodigoSedeSolicitante { get; }
        public string CodigoSedeDestino { get; }
        public string CodigoProducto { get; }
        public int CantidadSolicitada { get; }
        public string DestinoEntrega { get; }
        public DateTime FechaSolicitudUtc { get; }

        public SolicitudReservaRemotaDto(
            string idSolicitudReserva,
            string idPedido,
            string codigoSedeSolicitante,
            string codigoSedeDestino,
            string codigoProducto,
            int cantidadSolicitada,
            string destinoEntrega,
            DateTime fechaSolicitudUtc)
        {
            if (string.IsNullOrWhiteSpace(idSolicitudReserva))
                throw new ArgumentException("El identificador de la solicitud de reserva es obligatorio.", nameof(idSolicitudReserva));

            if (string.IsNullOrWhiteSpace(idPedido))
                throw new ArgumentException("El identificador del pedido es obligatorio.", nameof(idPedido));

            if (string.IsNullOrWhiteSpace(codigoSedeSolicitante))
                throw new ArgumentException("El código de la sede solicitante es obligatorio.", nameof(codigoSedeSolicitante));

            if (string.IsNullOrWhiteSpace(codigoSedeDestino))
                throw new ArgumentException("El código de la sede destino es obligatorio.", nameof(codigoSedeDestino));

            if (string.IsNullOrWhiteSpace(codigoProducto))
                throw new ArgumentException("El código del producto es obligatorio.", nameof(codigoProducto));

            if (cantidadSolicitada <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(cantidadSolicitada),
                    "La cantidad solicitada debe ser mayor que cero.");

            if (string.IsNullOrWhiteSpace(destinoEntrega))
                throw new ArgumentException("El destino de entrega es obligatorio.", nameof(destinoEntrega));

            IdSolicitudReserva = idSolicitudReserva.Trim();
            IdPedido = idPedido.Trim();
            CodigoSedeSolicitante = codigoSedeSolicitante.Trim();
            CodigoSedeDestino = codigoSedeDestino.Trim();
            CodigoProducto = codigoProducto.Trim();
            CantidadSolicitada = cantidadSolicitada;
            DestinoEntrega = destinoEntrega.Trim();
            FechaSolicitudUtc = fechaSolicitudUtc;
        }
    }
}