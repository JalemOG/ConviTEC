using System;

namespace Core
{
    public class ResultadoDescuentoInventario
    {
        public bool Exitoso { get; }
        public string CodigoProducto { get; }
        public int UnidadesDescontadas { get; }
        public int CantidadDisponibleActual { get; }
        public int CantidadReservadaActual { get; }
        public string Mensaje { get; }

        private ResultadoDescuentoInventario(
            bool exitoso,
            string codigoProducto,
            int unidadesDescontadas,
            int cantidadDisponibleActual,
            int cantidadReservadaActual,
            string mensaje)
        {
            Exitoso = exitoso;
            CodigoProducto = codigoProducto;
            UnidadesDescontadas = unidadesDescontadas;
            CantidadDisponibleActual = cantidadDisponibleActual;
            CantidadReservadaActual = cantidadReservadaActual;
            Mensaje = mensaje;
        }

        public static ResultadoDescuentoInventario Correcto(
            string codigoProducto,
            int unidadesDescontadas,
            int cantidadDisponibleActual,
            int cantidadReservadaActual) =>
            new(true, codigoProducto, unidadesDescontadas, cantidadDisponibleActual, cantidadReservadaActual, string.Empty);

        public static ResultadoDescuentoInventario Fallido(
            string codigoProducto,
            int unidadesDescontadas,
            string mensaje)
        {
            if (string.IsNullOrWhiteSpace(mensaje))
                throw new ArgumentException("El mensaje de error es obligatorio.", nameof(mensaje));

            return new ResultadoDescuentoInventario(false, codigoProducto, unidadesDescontadas, 0, 0, mensaje.Trim());
        }
    }
}