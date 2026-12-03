using System;

namespace Core
{
    public sealed class DisponibilidadSedeDto
    {
        public string CodigoSede { get; }
        public int UnidadesDisponibles { get; }
        public int UnidadesReservadas { get; }

        public DisponibilidadSedeDto(
            string codigoSede,
            int unidadesDisponibles,
            int unidadesReservadas)
        {
            if (string.IsNullOrWhiteSpace(codigoSede))
                throw new ArgumentException("El código de la sede es obligatorio.", nameof(codigoSede));

            if (unidadesDisponibles < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(unidadesDisponibles),
                    "Las unidades disponibles no pueden ser negativas.");

            if (unidadesReservadas < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(unidadesReservadas),
                    "Las unidades reservadas no pueden ser negativas.");

            CodigoSede = codigoSede.Trim();
            UnidadesDisponibles = unidadesDisponibles;
            UnidadesReservadas = unidadesReservadas;
        }
    }

    public sealed class ResumenCatalogoGlobalDto
    {
        private readonly DisponibilidadSedeDto[] _disponibilidadPorSede;

        public string CodigoProducto { get; }
        public string NombreProducto { get; }
        public string Categoria { get; }
        public decimal Precio { get; }
        public DisponibilidadSedeDto[] DisponibilidadPorSede => _disponibilidadPorSede;
        public int TotalUnidadesDisponibles { get; }
        public int TotalUnidadesReservadas { get; }

        public ResumenCatalogoGlobalDto(
            string codigoProducto,
            string nombreProducto,
            string categoria,
            decimal precio,
            DisponibilidadSedeDto[] disponibilidadPorSede)
        {
            if (string.IsNullOrWhiteSpace(codigoProducto))
                throw new ArgumentException("El código del producto es obligatorio.", nameof(codigoProducto));

            if (string.IsNullOrWhiteSpace(nombreProducto))
                throw new ArgumentException("El nombre del producto es obligatorio.", nameof(nombreProducto));

            if (precio < 0m)
                throw new ArgumentOutOfRangeException(nameof(precio), "El precio no puede ser negativo.");

            if (disponibilidadPorSede == null)
                throw new ArgumentNullException(nameof(disponibilidadPorSede));

            CodigoProducto = codigoProducto.Trim();
            NombreProducto = nombreProducto.Trim();
            Categoria = categoria?.Trim() ?? string.Empty;
            Precio = precio;

            _disponibilidadPorSede = new DisponibilidadSedeDto[disponibilidadPorSede.Length];
            int totalDisponibles = 0;
            int totalReservadas = 0;

            for (int i = 0; i < disponibilidadPorSede.Length; i++)
            {
                DisponibilidadSedeDto item = disponibilidadPorSede[i]
                    ?? throw new ArgumentException($"La disponibilidad en la posición {i} es nula.", nameof(disponibilidadPorSede));

                _disponibilidadPorSede[i] = item;
                totalDisponibles += item.UnidadesDisponibles;
                totalReservadas += item.UnidadesReservadas;
            }

            TotalUnidadesDisponibles = totalDisponibles;
            TotalUnidadesReservadas = totalReservadas;
        }
    }
}