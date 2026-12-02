using System;

namespace DataStructures
{
    public sealed class ResultadoDijkstra
    {
        private readonly int[] _distancias;
        private readonly int[] _predecesores;

        public int IndiceOrigen { get; }
        public int ValorInfinito { get; }
        public int[] Distancias => _distancias;
        public int[] Predecesores => _predecesores;

        public ResultadoDijkstra(
            int indiceOrigen,
            int[] distancias,
            int[] predecesores,
            int valorInfinito)
        {
            if (distancias == null)
                throw new ArgumentNullException(nameof(distancias));

            if (predecesores == null)
                throw new ArgumentNullException(nameof(predecesores));

            if (distancias.Length != predecesores.Length)
                throw new ArgumentException("Los arreglos de distancias y predecesores deben tener la misma longitud.");

            if (indiceOrigen < 0 || indiceOrigen >= distancias.Length)
                throw new ArgumentOutOfRangeException(nameof(indiceOrigen));

            IndiceOrigen = indiceOrigen;
            _distancias = distancias;
            _predecesores = predecesores;
            ValorInfinito = valorInfinito;
        }

        public bool EsAlcanzable(int indiceDestino)
        {
            if (indiceDestino < 0 || indiceDestino >= _distancias.Length)
                return false;

            return _distancias[indiceDestino] < ValorInfinito;
        }

        public int ObtenerDistancia(int indiceDestino)
        {
            if (!EsAlcanzable(indiceDestino))
                return ValorInfinito;

            return _distancias[indiceDestino];
        }

        public int[] ReconstruirCamino(int indiceDestino)
        {
            if (!EsAlcanzable(indiceDestino))
                return Array.Empty<int>();

            // En el peor caso el camino simple pasa por todos los vértices una sola vez
            int[] bufferInverso = new int[_distancias.Length];
            int pasos = 0;
            int actual = indiceDestino;

            while (actual != -1 && pasos < bufferInverso.Length)
            {
                bufferInverso[pasos++] = actual;
                if (actual == IndiceOrigen)
                    break;

                actual = _predecesores[actual];
            }

            if (pasos == 0 || bufferInverso[pasos - 1] != IndiceOrigen)
                return Array.Empty<int>();

            int[] camino = new int[pasos];
            for (int i = 0; i < pasos; i++)
            {
                camino[i] = bufferInverso[pasos - 1 - i];
            }

            return camino;
        }

        public int ObtenerIndiceDestinoMasCercano(int[] indicesDestinos)
        {
            if (indicesDestinos == null || indicesDestinos.Length == 0)
                return -1;

            int mejorIndiceDestino = -1;
            int menorDistancia = ValorInfinito;

            for (int i = 0; i < indicesDestinos.Length; i++)
            {
                int candidato = indicesDestinos[i];
                if (!EsAlcanzable(candidato))
                    continue;

                int distancia = _distancias[candidato];
                if (distancia < menorDistancia)
                {
                    menorDistancia = distancia;
                    mejorIndiceDestino = candidato;
                }
            }

            return mejorIndiceDestino;
        }

        public int ObtenerMenorDistancia(int[] indicesDestinos)
        {
            int mejorIndice = ObtenerIndiceDestinoMasCercano(indicesDestinos);
            if (mejorIndice == -1)
                return ValorInfinito;

            return _distancias[mejorIndice];
        }
    }
}