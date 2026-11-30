using System;

namespace Core
{
    public class ItemInventarioSede
    {
        public string CodigoSede { get; }
        public Producto Producto { get; }
        public int CantidadDisponible { get; private set; }
        public int CantidadReservada { get; private set; }

        public ItemInventarioSede(string codigoSede, Producto producto, int cantidadInicial)
        {
            if (string.IsNullOrWhiteSpace(codigoSede))
                throw new ArgumentException("El código de la sede es obligatorio.", nameof(codigoSede));

            Producto = producto ?? throw new ArgumentNullException(nameof(producto));

            if (cantidadInicial < 0)
                throw new ArgumentOutOfRangeException(nameof(cantidadInicial), "La cantidad inicial no puede ser negativa.");

            CodigoSede = codigoSede.Trim();
            CantidadDisponible = cantidadInicial;
            CantidadReservada = 0;
        }

        public void AgregarStock(int cantidad)
        {
            if (cantidad <= 0)
                throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad a incorporar debe ser mayor que cero.");

            CantidadDisponible += cantidad;
        }

        public bool Reservar(int cantidad)
        {
            if (cantidad <= 0)
                throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad a reservar debe ser mayor que cero.");

            if (CantidadDisponible - CantidadReservada < cantidad)
                return false;

            CantidadReservada += cantidad;
            return true;
        }

        public void LiberarReserva(int cantidad)
        {
            if (cantidad <= 0)
                throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad a liberar debe ser mayor que cero.");

            if (CantidadReservada < cantidad)
                throw new InvalidOperationException("No se pueden liberar más unidades de las reservadas.");

            CantidadReservada -= cantidad;
        }

        public void ConfirmarReserva(int cantidad)
        {
            if (cantidad <= 0)
                throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad a confirmar debe ser mayor que cero.");

            if (CantidadReservada < cantidad)
                throw new InvalidOperationException("No hay suficientes unidades reservadas para confirmar.");

            if (CantidadDisponible < cantidad)
                throw new InvalidOperationException("No hay suficiente cantidad disponible para confirmar la reserva.");

            CantidadReservada -= cantidad;
            CantidadDisponible -= cantidad;
        }

        public bool DescontarDirecto(int cantidad)
        {
            if (cantidad <= 0)
                throw new ArgumentOutOfRangeException(nameof(cantidad), "La cantidad a descontar debe ser mayor que cero.");

            if (CantidadDisponible - CantidadReservada < cantidad)
                return false;

            CantidadDisponible -= cantidad;
            return true;
        }
    }
}