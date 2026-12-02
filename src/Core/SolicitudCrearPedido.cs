using System;

namespace Core
{
    public class SolicitudItemPedido
    {
        public string CodigoProducto { get; }
        public int Cantidad { get; }

        public SolicitudItemPedido(string codigoProducto, int cantidad)
        {
            CodigoProducto = codigoProducto?.Trim() ?? string.Empty;
            Cantidad = cantidad;
        }
    }

    public class SolicitudCrearPedido
    {
        private readonly SolicitudItemPedido[] _items;

        public string CodigoSedeOrigen { get; }
        public string DestinoEntrega { get; }
        public SolicitudItemPedido[] Items => _items;

        public SolicitudCrearPedido(
            string codigoSedeOrigen,
            string destinoEntrega,
            SolicitudItemPedido[]? items)
        {
            CodigoSedeOrigen = codigoSedeOrigen?.Trim() ?? string.Empty;
            DestinoEntrega = destinoEntrega?.Trim() ?? string.Empty;

            if (items == null)
            {
                _items = Array.Empty<SolicitudItemPedido>();
            }
            else
            {
                _items = new SolicitudItemPedido[items.Length];
                Array.Copy(items, _items, items.Length);
            }
        }
    }
}