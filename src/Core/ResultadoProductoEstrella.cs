using System;

namespace Core
{
    public sealed class ResultadoProductoEstrella
    {
        public bool HayProductoEstrella { get; }
        public string CodigoProducto { get; }
        public string NombreProducto { get; }
        public string Categoria { get; }
        public int UnidadesVendidasTotales { get; }
        public decimal IngresoTotalGenerado { get; }
        public string MotivoSinResultado { get; }

        private ResultadoProductoEstrella(
            bool hayProductoEstrella,
            string codigoProducto,
            string nombreProducto,
            string categoria,
            int unidadesVendidasTotales,
            decimal ingresoTotalGenerado,
            string motivoSinResultado)
        {
            HayProductoEstrella = hayProductoEstrella;
            CodigoProducto = codigoProducto;
            NombreProducto = nombreProducto;
            Categoria = categoria;
            UnidadesVendidasTotales = unidadesVendidasTotales;
            IngresoTotalGenerado = ingresoTotalGenerado;
            MotivoSinResultado = motivoSinResultado;
        }

        public static ResultadoProductoEstrella Encontrado(
            string codigoProducto,
            string nombreProducto,
            string categoria,
            int unidadesVendidasTotales,
            decimal ingresoTotalGenerado)
        {
            if (string.IsNullOrWhiteSpace(codigoProducto))
                throw new ArgumentException("El código del producto es obligatorio.", nameof(codigoProducto));

            if (unidadesVendidasTotales <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(unidadesVendidasTotales),
                    "Las unidades vendidas deben ser mayores que cero.");

            if (ingresoTotalGenerado < 0m)
                throw new ArgumentOutOfRangeException(
                    nameof(ingresoTotalGenerado),
                    "El ingreso total no puede ser negativo.");

            return new ResultadoProductoEstrella(
                hayProductoEstrella: true,
                codigoProducto: codigoProducto.Trim(),
                nombreProducto: nombreProducto?.Trim() ?? string.Empty,
                categoria: categoria?.Trim() ?? string.Empty,
                unidadesVendidasTotales: unidadesVendidasTotales,
                ingresoTotalGenerado: ingresoTotalGenerado,
                motivoSinResultado: string.Empty);
        }

        public static ResultadoProductoEstrella SinVentas(string motivo)
        {
            if (string.IsNullOrWhiteSpace(motivo))
                throw new ArgumentException("El motivo es obligatorio.", nameof(motivo));

            return new ResultadoProductoEstrella(
                hayProductoEstrella: false,
                codigoProducto: string.Empty,
                nombreProducto: string.Empty,
                categoria: string.Empty,
                unidadesVendidasTotales: 0,
                ingresoTotalGenerado: 0m,
                motivoSinResultado: motivo.Trim());
        }
    }
}