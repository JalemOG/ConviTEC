using System;

namespace Infrastructure
{
    public sealed class RabbitMqConfiguracion
    {
        public string HostName { get; }
        public int Port { get; }
        public string UserName { get; }
        public string Password { get; }
        public string VirtualHost { get; }
        public string ExchangeReservas { get; }
        public string PrefijoRoutingKey { get; }

        public RabbitMqConfiguracion(
            string hostName,
            int port = 5672,
            string userName = "guest",
            string password = "guest",
            string virtualHost = "/",
            string exchangeReservas = "convitec.reservas.exchange",
            string prefijoRoutingKey = "reservas.solicitud")
        {
            if (string.IsNullOrWhiteSpace(hostName))
                throw new ArgumentException("El host de RabbitMQ es obligatorio.", nameof(hostName));

            if (port <= 0 || port > 65535)
                throw new ArgumentOutOfRangeException(nameof(port), "El puerto de RabbitMQ debe estar entre 1 y 65535.");

            if (string.IsNullOrWhiteSpace(exchangeReservas))
                throw new ArgumentException("El nombre del exchange de reservas es obligatorio.", nameof(exchangeReservas));

            HostName = hostName.Trim();
            Port = port;
            UserName = userName ?? "guest";
            Password = password ?? "guest";
            VirtualHost = string.IsNullOrWhiteSpace(virtualHost) ? "/" : virtualHost.Trim();
            ExchangeReservas = exchangeReservas.Trim();
            PrefijoRoutingKey = string.IsNullOrWhiteSpace(prefijoRoutingKey)
                ? "reservas.solicitud"
                : prefijoRoutingKey.Trim();
        }
    }
}