using System;
using System.Text;
using System.Text.Json;
using Core;
using RabbitMQ.Client;

namespace Infrastructure
{
    public sealed class RabbitMqPublicadorReservasAdapter : IPublicadorMensajesReserva, IDisposable
    {
        private readonly RabbitMqConfiguracion _config;
        private readonly IConnection _connection;
        private readonly IModel _channel;
        private readonly JsonSerializerOptions _jsonOptions;
        private bool _disposed;

        public RabbitMqPublicadorReservasAdapter(RabbitMqConfiguracion config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));

            var factory = new ConnectionFactory
            {
                HostName = _config.HostName,
                Port = _config.Port,
                UserName = _config.UserName,
                Password = _config.Password,
                VirtualHost = _config.VirtualHost
            };

            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();

            _channel.ExchangeDeclare(
                exchange: _config.ExchangeReservas,
                type: ExchangeType.Topic,
                durable: true,
                autoDelete: false,
                arguments: null);

            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = false
            };
        }

        public void PublicarSolicitudReserva(SolicitudReservaRemotaDto solicitud)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(RabbitMqPublicadorReservasAdapter));

            if (solicitud == null)
                throw new ArgumentNullException(nameof(solicitud));

            string routingKey = $"{_config.PrefijoRoutingKey}.{solicitud.CodigoSedeDestino.Trim()}";
            string json = JsonSerializer.Serialize(solicitud, _jsonOptions);
            byte[] body = Encoding.UTF8.GetBytes(json);

            IBasicProperties props = _channel.CreateBasicProperties();
            props.Persistent = true;
            props.ContentType = "application/json";
            props.MessageId = solicitud.IdSolicitudReserva;
            props.CorrelationId = solicitud.IdPedido;
            props.Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds());

            _channel.BasicPublish(
                exchange: _config.ExchangeReservas,
                routingKey: routingKey,
                mandatory: false,
                basicProperties: props,
                body: body);
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;

            try
            {
                if (_channel.IsOpen)
                    _channel.Close();
                _channel.Dispose();
            }
            catch
            {
                // Evita fallos al liberar recursos durante el cierre
            }

            try
            {
                if (_connection.IsOpen)
                    _connection.Close();
                _connection.Dispose();
            }
            catch
            {
                // Evita fallos al liberar recursos durante el cierre
            }
        }
    }
}