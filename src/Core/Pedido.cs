using System;

namespace Core
{
    public class Pedido
    {
        private readonly ItemPedido[] _items;
        private readonly string[] _sedesInvolucradas;

        public string Id { get; }
        public DateTime FechaCreacion { get; }
        public string CodigoSedeOrigen { get; }
        public string DestinoEntrega { get; }
        public EstadoPedido Estado { get; private set; }

        public ItemPedido[] Items => _items;
        public string[] SedesInvolucradas => _sedesInvolucradas;

        public decimal MontoTotal
        {
            get
            {
                decimal total = 0m;
                for (int i = 0; i < _items.Length; i++)
                {
                    total += _items[i].Subtotal;
                }
                return total;
            }
        }

        public Pedido(
            string id,
            string codigoSedeOrigen,
            string destinoEntrega,
            ItemPedido[] items,
            string[]? sedesInvolucradas = null,
            DateTime? fechaCreacion = null)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("El identificador del pedido es obligatorio.", nameof(id));

            if (string.IsNullOrWhiteSpace(codigoSedeOrigen))
                throw new ArgumentException("La sede de origen es obligatoria.", nameof(codigoSedeOrigen));

            if (string.IsNullOrWhiteSpace(destinoEntrega))
                throw new ArgumentException("El destino de entrega es obligatorio.", nameof(destinoEntrega));

            if (items == null || items.Length == 0)
                throw new ArgumentException("El pedido debe contener al menos un producto.", nameof(items));

            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] == null)
                    throw new ArgumentException("Ningún ítem del pedido puede ser nulo.", nameof(items));
            }

            Id = id.Trim();
            CodigoSedeOrigen = codigoSedeOrigen.Trim();
            DestinoEntrega = destinoEntrega.Trim();
            FechaCreacion = fechaCreacion ?? DateTime.UtcNow;
            Estado = EstadoPedido.Pendiente;

            _items = new ItemPedido[items.Length];
            Array.Copy(items, _items, items.Length);

            if (sedesInvolucradas != null && sedesInvolucradas.Length > 0)
            {
                _sedesInvolucradas = new string[sedesInvolucradas.Length];
                for (int i = 0; i < sedesInvolucradas.Length; i++)
                {
                    _sedesInvolucradas[i] = sedesInvolucradas[i]?.Trim() ?? string.Empty;
                }
            }
            else
            {
                _sedesInvolucradas = new[] { CodigoSedeOrigen };
            }
        }

        public void CambiarEstado(EstadoPedido nuevoEstado)
        {
            Estado = nuevoEstado;
        }
    }
}