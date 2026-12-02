using System;

namespace DataStructures
{
    public sealed class Dijkstra
    {
        public ResultadoDijkstra CalcularDesde(
            GrafoMatrizAdyacencia grafo,
            string nombreOrigen,
            int[]? indicesDestinosPendientes = null)
        {
            if (grafo == null)
                throw new ArgumentNullException(nameof(grafo));

            if (string.IsNullOrWhiteSpace(nombreOrigen))
                throw new ArgumentException("El nombre del vértice de origen es obligatorio.", nameof(nombreOrigen));

            int indiceOrigen = grafo.ObtenerIndiceVertice(nombreOrigen.Trim());
            if (indiceOrigen == -1)
                throw new ArgumentException($"El vértice de origen '{nombreOrigen}' no existe en el grafo.", nameof(nombreOrigen));

            return CalcularDesdeIndices(
                grafo.ObtenerMatriz(),
                grafo.TotalVertices,
                indiceOrigen,
                GrafoMatrizAdyacencia.Infinito,
                indicesDestinosPendientes);
        }

        public ResultadoDijkstra CalcularDesdeIndices(
            int[,] matrizAdyacencia,
            int cantidadVertices,
            int indiceOrigen,
            int valorInfinito,
            int[]? indicesDestinosPendientes = null)
        {
            if (matrizAdyacencia == null)
                throw new ArgumentNullException(nameof(matrizAdyacencia));

            if (cantidadVertices <= 0)
                throw new ArgumentOutOfRangeException(nameof(cantidadVertices), "El grafo debe tener al menos un vértice.");

            int filas = matrizAdyacencia.GetLength(0);
            int columnas = matrizAdyacencia.GetLength(1);
            if (filas < cantidadVertices || columnas < cantidadVertices)
                throw new ArgumentException("Las dimensiones de la matriz de adyacencia son menores que la cantidad de vértices.", nameof(matrizAdyacencia));

            if (indiceOrigen < 0 || indiceOrigen >= cantidadVertices)
                throw new ArgumentOutOfRangeException(nameof(indiceOrigen), "El índice de origen está fuera de rango.");

            int[] distancias = new int[cantidadVertices];
            bool[] visitados = new bool[cantidadVertices];
            int[] predecesores = new int[cantidadVertices];

            InicializarEstructuras(
                cantidadVertices,
                indiceOrigen,
                valorInfinito,
                distancias,
                visitados,
                predecesores);

            for (int iteracion = 0; iteracion < cantidadVertices; iteracion++)
            {
                if (TodosDestinosResueltos(indicesDestinosPendientes, visitados))
                    break;

                int actual = ObtenerNodoMinimoNoVisitado(
                    distancias,
                    visitados,
                    cantidadVertices,
                    valorInfinito);

                if (actual == -1)
                    break;

                visitados[actual] = true;

                RelajarVecinos(
                    actual,
                    matrizAdyacencia,
                    cantidadVertices,
                    valorInfinito,
                    distancias,
                    visitados,
                    predecesores);
            }

            return new ResultadoDijkstra(indiceOrigen, distancias, predecesores, valorInfinito);
        }

        private static void InicializarEstructuras(
            int cantidadVertices,
            int indiceOrigen,
            int valorInfinito,
            int[] distancias,
            bool[] visitados,
            int[] predecesores)
        {
            for (int i = 0; i < cantidadVertices; i++)
            {
                distancias[i] = valorInfinito;
                visitados[i] = false;
                predecesores[i] = -1;
            }

            distancias[indiceOrigen] = 0;
        }

        private static int ObtenerNodoMinimoNoVisitado(
            int[] distancias,
            bool[] visitados,
            int cantidadVertices,
            int valorInfinito)
        {
            int mejorIndice = -1;
            int menorDistancia = valorInfinito;

            for (int i = 0; i < cantidadVertices; i++)
            {
                if (!visitados[i] && distancias[i] < menorDistancia)
                {
                    menorDistancia = distancias[i];
                    mejorIndice = i;
                }
            }

            return mejorIndice;
        }

        private static void RelajarVecinos(
            int actual,
            int[,] matrizAdyacencia,
            int cantidadVertices,
            int valorInfinito,
            int[] distancias,
            bool[] visitados,
            int[] predecesores)
        {
            int distanciaActual = distancias[actual];
            if (distanciaActual >= valorInfinito)
                return;

            for (int vecino = 0; vecino < cantidadVertices; vecino++)
            {
                if (vecino == actual || visitados[vecino])
                    continue;

                int pesoArista = matrizAdyacencia[actual, vecino];
                if (pesoArista <= 0 || pesoArista >= valorInfinito)
                    continue;

                if (pesoArista > valorInfinito - distanciaActual)
                    continue;

                int nuevaDistancia = distanciaActual + pesoArista;
                if (nuevaDistancia < distancias[vecino])
                {
                    distancias[vecino] = nuevaDistancia;
                    predecesores[vecino] = actual;
                }
            }
        }

        private static bool TodosDestinosResueltos(
            int[]? indicesDestinosPendientes,
            bool[] visitados)
        {
            if (indicesDestinosPendientes == null || indicesDestinosPendientes.Length == 0)
                return false;

            for (int i = 0; i < indicesDestinosPendientes.Length; i++)
            {
                int destino = indicesDestinosPendientes[i];
                if (destino < 0 || destino >= visitados.Length)
                    continue;

                if (!visitados[destino])
                    return false;
            }

            return true;
        }
    }
}