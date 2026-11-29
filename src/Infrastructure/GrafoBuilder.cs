using System;
using DataStructures;

namespace Infrastructure
{
    public class GrafoBuilder
    {
        public static GrafoMatrizAdyacencia ConstruirDesdeRutas(RutaDto[] rutas)
        {
            if (rutas == null || rutas.Length == 0)
            {
                return new GrafoMatrizAdyacencia(0);
            }

            // FASE 1: Determinar la cantidad exacta de vértices únicos usando arreglos nativos
            string[] verticesUnicos = new string[rutas.Length * 2];
            int totalUnicos = 0;

            for (int i = 0; i < rutas.Length; i++)
            {
                var ruta = rutas[i];
                if (ruta == null) continue;

                ValidarRuta(ruta);

                string origen = ruta.Origen.Trim();
                string destino = ruta.Destino.Trim();

                if (!ExisteEnArreglo(verticesUnicos, totalUnicos, origen))
                {
                    verticesUnicos[totalUnicos++] = origen;
                }

                if (!ExisteEnArreglo(verticesUnicos, totalUnicos, destino))
                {
                    verticesUnicos[totalUnicos++] = destino;
                }
            }

            // FASE 2: Crear el grafo con capacidad exacta y poblar aristas
            var grafo = new GrafoMatrizAdyacencia(totalUnicos);

            for (int i = 0; i < rutas.Length; i++)
            {
                var ruta = rutas[i];
                if (ruta == null) continue;

                grafo.AgregarArista(ruta.Origen.Trim(), ruta.Destino.Trim(), ruta.Tiempo);
            }

            return grafo;
        }

        private static bool ExisteEnArreglo(string[] arreglo, int limite, string valor)
        {
            for (int i = 0; i < limite; i++)
            {
                if (string.Equals(arreglo[i], valor, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static void ValidarRuta(RutaDto ruta)
        {
            if (string.IsNullOrWhiteSpace(ruta.Origen) || string.IsNullOrWhiteSpace(ruta.Destino))
            {
                throw new ArgumentException($"La ruta '{ruta.Id}' tiene un origen o destino inválido.");
            }

            if (ruta.Tiempo <= 0)
            {
                throw new ArgumentException($"La ruta '{ruta.Id}' debe tener un tiempo de traslado mayor a cero.");
            }
        }
    }
}