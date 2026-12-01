namespace Core
{
    public class ResumenInventarioLocal
    {
        public string CodigoProducto { get; }
        public string NombreProducto { get; }
        public string Categoria { get; }
        public decimal Precio { get; }
        public int UnidadesDisponibles { get; }
        public int UnidadesReservadas { get; }

        public ResumenInventarioLocal(
            string codigoProducto,
            string nombreProducto,
            string categoria,
            decimal precio,
            int unidadesDisponibles,
            int unidadesReservadas)
        {
            CodigoProducto = codigoProducto;
            NombreProducto = nombreProducto;
            Categoria = categoria;
            Precio = precio;
            UnidadesDisponibles = unidadesDisponibles;
            UnidadesReservadas = unidadesReservadas;
        }
    }
}