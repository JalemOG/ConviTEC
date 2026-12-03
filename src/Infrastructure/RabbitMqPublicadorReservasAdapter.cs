using System;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Core;
using RabbitMQ.Client;

namespace Infrastructure
{
    public sealed class RabbitMqPublicadorReservasAdapter : IPublicadorMensajesReserva, IDisposable
    {
        private readonly RabbitMqConfiguracion _config;
        private readonly IConnection _connection;
        private readonly IChannel _channel;
        private readonly JsonSerializerOptions _jsonOptions;
        private bool _disposed;

        private RabbitMqPublicadorReservasAdapter(
            RabbitMqConfiguracion config,
            IConnection connection,
            IChannel channel)
        {
            _config = config;
            _connection = connection;
            _channel = channel;
            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = false
            };
        }

        public static async Task<RabbitMqPublicadorReservasAdapter> CrearAsync(RabbitMqConfiguracion config)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            var factory = new ConnectionFactory
            {
                HostName = config.HostName,
                Port = config.Port,
                UserName = config.UserName,
                Password = config.Password,
                VirtualHost = config.VirtualHost
            };

            IConnection connection = await factory.CreateConnectionAsync().ConfigureAwait(false);
            IChannel channel = await connection.CreateChannelAsync().ConfigureAwait(false);

            await channel.ExchangeDeclareAsync(
                exchange: config.ExchangeReservas,
                type: ExchangeType.Topic,
                durable: true,
                autoDelete: false,
                arguments: null).ConfigureAwait(false);

            return new RabbitMqPublicadorReservasAdapter(config, connection, channel);
        }

        public void PublicarSolicitudReserva(SolicitudReservaRemotaDto solicitud)
        {
            PublicarSolicitudReservaAsync(solicitud).GetAwaiter().GetResult();
        }

        public async Task PublicarSolicitudReservaAsync(SolicitudReservaRemotaDto solicitud)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(RabbitMqPublicadorReservasAdapter));

            if (solicitud == null)
                throw new ArgumentNullException(nameof(solicitud));

            string routingKey = $"{_config.PrefijoRoutingKey}.{solicitud.CodigoSedeDestino.Trim()}";
            string json = JsonSerializer.Serialize(solicitud, _jsonOptions);
            byte[] body = Encoding.UTF8.GetBytes(json);

            var props = new BasicProperties
            {
                Persistent = true,
                ContentType = "application/json",
                MessageId = solicitud.IdSolicitudReserva,
                CorrelationId = solicitud.IdPedido,
                Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            };

            await _channel.BasicPublishAsync(
                exchange: _config.ExchangeReservas,
                routingKey: routingKey,
                mandatory: false,
                basicProperties: props,
                body: body).ConfigureAwait(false);
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;

            try
            {
                _channel.Dispose();
            }
            catch
            {
                // Evita fallos al liberar el canal
            }

            try
            {
                _connection.Dispose();
            }
            catch
            {
                // Evita fallos al liberar la conexión
            }
        }
    }
}