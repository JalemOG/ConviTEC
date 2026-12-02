using System;

namespace Core
{
    public class ResultadoIncorporacionInventario
    {
        public bool Exitoso { get; }
        public string CodigoProducto { get; }
        public int UnidadesIncorporadas { get; }
        public int CantidadDisponibleActual { get; }
        public string Mensaje { get; }

        private ResultadoIncorporacionInventario(
            bool exitoso,
            string codigoProducto,
            int unidadesIncorporadas,
            int cantidadDisponibleActual,
            string mensaje)
        {
            Exitoso = exitoso;
            CodigoProducto = codigoProducto;
            UnidadesIncorporadas = unidadesIncorporadas;
            CantidadDisponibleActual = cantidadDisponibleActual;
            Mensaje = mensaje;
        }

        public static ResultadoIncorporacionInventario Correcto(
            string codigoProducto,
            int unidadesIncorporadas,
            int cantidadDisponibleActual)
        {
            return new ResultadoIncorporacionInventario(
                exitoso: true,
                codigoProducto: codigoProducto,
                unidadesIncorporadas: unidadesIncorporadas,
                cantidadDisponibleActual: cantidadDisponibleActual,
                mensaje: string.Empty);
        }

        public static ResultadoIncorporacionInventario Fallido(
            string codigoProducto,
            int unidadesIncorporadas,
            string mensaje)
        {
            if (string.IsNullOrWhiteSpace(mensaje))
                throw new ArgumentException("El mensaje de error es obligatorio.", nameof(mensaje));

            return new ResultadoIncorporacionInventario(
                exitoso: false,
                codigoProducto: codigoProducto,
                unidadesIncorporadas: unidadesIncorporadas,
                cantidadDisponibleActual: 0,
                mensaje: mensaje.Trim());
        }
    }
}