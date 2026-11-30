using System;

namespace Core
{
    public class Producto
    {
        public string Codigo { get; }
        public string Nombre { get; }
        public string Descripcion { get; }
        public string Categoria { get; }
        public decimal Precio { get; private set; }

        public Producto(string codigo, string nombre, string descripcion, string categoria, decimal precio)
        {
            if (string.IsNullOrWhiteSpace(codigo))
                throw new ArgumentException("El código del producto es obligatorio.", nameof(codigo));

            if (string.IsNullOrWhiteSpace(nombre))
                throw new ArgumentException("El nombre del producto es obligatorio.", nameof(nombre));

            if (precio < 0)
                throw new ArgumentOutOfRangeException(nameof(precio), "El precio no puede ser negativo.");

            Codigo = codigo.Trim();
            Nombre = nombre.Trim();
            Descripcion = descripcion?.Trim() ?? string.Empty;
            Categoria = categoria?.Trim() ?? string.Empty;
            Precio = precio;
        }

        public void ActualizarPrecio(decimal nuevoPrecio)
        {
            if (nuevoPrecio < 0)
                throw new ArgumentOutOfRangeException(nameof(nuevoPrecio), "El precio no puede ser negativo.");

            Precio = nuevoPrecio;
        }
    }
}