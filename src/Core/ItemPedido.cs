using System;

namespace Core
{
    public class ItemPedido
    {
        public Producto Producto { get; }
        public int Cantidad { get; }
        public decimal PrecioUnitario { get; }
        public decimal Subtotal => Cantidad * PrecioUnitario;

        public ItemPedido(Producto producto, int cantidad, decimal precioUnitario)
        {
            Producto = producto ?? throw new ArgumentNullException(nameof(producto));

            if (cantidad <= 0)
                throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad solicitada debe ser mayor que cero.");

            if (precioUnitario < 0)
                throw new ArgumentOutOfRangeException(nameof(precioUnitario), "El precio unitario no puede ser negativo.");

            Cantidad = cantidad;
            PrecioUnitario = precioUnitario;
        }
    }
}