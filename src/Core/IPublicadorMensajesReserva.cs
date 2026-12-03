namespace Core
{
    public interface IPublicadorMensajesReserva
    {
        void PublicarSolicitudReserva(SolicitudReservaRemotaDto solicitud);
    }
}