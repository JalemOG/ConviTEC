using System;

namespace Core
{
    public sealed class EstadoRecorridoEntrega
    {
        private string[] _destinosVisitados;
        private int _cantidadDestinosVisitados;

        public string SedeOrigen { get; }
        public string UbicacionActual { get; private set; }
        public int TiempoTotalMinutos { get; private set; }
        public int CantidadEntregasRealizadas { get; private set; }

        public EstadoRecorridoEntrega(string sedeOrigen)
        {
            if (string.IsNullOrWhiteSpace(sedeOrigen))
                throw new ArgumentException("La sede de origen es obligatoria.", nameof(sedeOrigen));

            string origenNormalizado = sedeOrigen.Trim();
            SedeOrigen = origenNormalizado;
            UbicacionActual = origenNormalizado;
            TiempoTotalMinutos = 0;
            CantidadEntregasRealizadas = 0;

            _destinosVisitados = new string[4];
            _cantidadDestinosVisitados = 0;
        }

        public void RegistrarEntrega(string destinoVisitado, int tiempoTramoMinutos)
        {
            if (Finalizado)
                throw new InvalidOperationException("No se pueden registrar entregas en un recorrido ya finalizado.");

            if (string.IsNullOrWhiteSpace(destinoVisitado))
                throw new ArgumentException("El destino visitado es obligatorio.", nameof(destinoVisitado));

            if (tiempoTramoMinutos < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(tiempoTramoMinutos),
                    "El tiempo del tramo no puede ser negativo.");

            string destinoNormalizado = destinoVisitado.Trim();
            UbicacionActual = destinoNormalizado;
            TiempoTotalMinutos += tiempoTramoMinutos;
            CantidadEntregasRealizadas++;

            RegistrarDestinoEnArreglo(destinoNormalizado);
        }

        public void ActualizarUbicacion(string nuevoDestino)
        {
            if (string.IsNullOrWhiteSpace(nuevoDestino))
                throw new ArgumentException("El nuevo destino de ubicación es obligatorio.", nameof(nuevoDestino));

            UbicacionActual = nuevoDestino.Trim();
            RegistrarDestinoEnArreglo(UbicacionActual);
        }

        public void RegistrarEntrega(string destinoVisitado, int tiempoTramoMinutos)
        {
            if (string.IsNullOrWhiteSpace(destinoVisitado))
                throw new ArgumentException("El destino visitado es obligatorio.", nameof(destinoVisitado));

            if (tiempoTramoMinutos < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(tiempoTramoMinutos),
                    "El tiempo del tramo no puede ser negativo.");

            ActualizarUbicacion(destinoVisitado);
            TiempoTotalMinutos += tiempoTramoMinutos;
            CantidadEntregasRealizadas++;
        }

        public string[] ObtenerDestinosVisitados()
        {
            var resultado = new string[_cantidadDestinosVisitados];
            for (int i = 0; i < _cantidadDestinosVisitados; i++)
            {
                resultado[i] = _destinosVisitados[i];
            }

            return resultado;
        }

        private void RegistrarDestinoEnArreglo(string destino)
        {
            if (_cantidadDestinosVisitados == _destinosVisitados.Length)
            {
                var nuevoArreglo = new string[_destinosVisitados.Length * 2];
                for (int i = 0; i < _destinosVisitados.Length; i++)
                {
                    nuevoArreglo[i] = _destinosVisitados[i];
                }

                _destinosVisitados = nuevoArreglo;
            }

            _destinosVisitados[_cantidadDestinosVisitados] = destino;
            _cantidadDestinosVisitados++;
        }
    }
}