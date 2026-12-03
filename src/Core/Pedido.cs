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
        public int? MinutosTraslado { get; private set; }

        public ItemPedido[] Items => ClonarItems(_items);
        public string[] SedesInvolucradas => ClonarStrings(_sedesInvolucradas);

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
            MinutosTraslado = null;

            _items = ClonarItems(items);
            _sedesInvolucradas = ConstruirSedesInvolucradas(CodigoSedeOrigen, sedesInvolucradas);
        }

        public void CambiarEstado(EstadoPedido nuevoEstado)
        {
            Estado = nuevoEstado;
        }

        public void RegistrarEntrega(int minutosTraslado)
        {
            if (minutosTraslado < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(minutosTraslado),
                    "Los minutos de traslado no pueden ser negativos.");

            Estado = EstadoPedido.Entregado;
            MinutosTraslado = minutosTraslado;
        }

        private static ItemPedido[] ClonarItems(ItemPedido[] origen)
        {
            var copia = new ItemPedido[origen.Length];
            Array.Copy(origen, copia, origen.Length);
            return copia;
        }

        private static string[] ClonarStrings(string[] origen)
        {
            var copia = new string[origen.Length];
            Array.Copy(origen, copia, origen.Length);
            return copia;
        }

        private static string[] ConstruirSedesInvolucradas(string sedeOrigen, string[]? sedesEntrada)
        {
            if (sedesEntrada == null || sedesEntrada.Length == 0)
                return new[] { sedeOrigen };

            var temporales = new string[sedesEntrada.Length];
            int count = 0;

            for (int i = 0; i < sedesEntrada.Length; i++)
            {
                if (!string.IsNullOrWhiteSpace(sedesEntrada[i]))
                {
                    temporales[count] = sedesEntrada[i].Trim();
                    count++;
                }
            }

            if (count == 0)
                return new[] { sedeOrigen };

            var resultado = new string[count];
            Array.Copy(temporales, resultado, count);
            return resultado;
        }
    }
}
