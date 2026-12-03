using System;

namespace Core
{
    public sealed class ObtenerPeoresPedidos
    {
        public ResultadoRendimientoPedido[] Ejecutar(
            ResultadoRendimientoPedido[]? rendimientos,
            int? limite = null)
        {
            if (limite.HasValue && limite.Value <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(limite),
                    "El límite de pedidos debe ser mayor que cero.");
            }

            if (rendimientos == null || rendimientos.Length == 0)
            {
                return Array.Empty<ResultadoRendimientoPedido>();
            }

            // Copiar arreglo original para no mutar la salida del RF-24
            var copia = new ResultadoRendimientoPedido[rendimientos.Length];
            for (int i = 0; i < rendimientos.Length; i++)
            {
                copia[i] = rendimientos[i]
                    ?? throw new ArgumentNullException(
                        nameof(rendimientos),
                        $"El elemento en la posición {i} no puede ser nulo.");
            }

            if (copia.Length > 1)
            {
                var auxiliar = new ResultadoRendimientoPedido[copia.Length];
                MergeSort(copia, auxiliar, 0, copia.Length - 1);
            }

            if (!limite.HasValue || limite.Value >= copia.Length)
            {
                return copia;
            }

            int cantidadResultado = limite.Value;
            var filtrados = new ResultadoRendimientoPedido[cantidadResultado];
            for (int i = 0; i < cantidadResultado; i++)
            {
                filtrados[i] = copia[i];
            }

            return filtrados;
        }

        private static void MergeSort(
            ResultadoRendimientoPedido[] arreglo,
            ResultadoRendimientoPedido[] auxiliar,
            int izquierda,
            int derecha)
        {
            if (izquierda >= derecha)
            {
                return;
            }

            int medio = izquierda + (derecha - izquierda) / 2;

            MergeSort(arreglo, auxiliar, izquierda, medio);
            MergeSort(arreglo, auxiliar, medio + 1, derecha);
            Merge(arreglo, auxiliar, izquierda, medio, derecha);
        }

        private static void Merge(
            ResultadoRendimientoPedido[] arreglo,
            ResultadoRendimientoPedido[] auxiliar,
            int izquierda,
            int medio,
            int derecha)
        {
            for (int k = izquierda; k <= derecha; k++)
            {
                auxiliar[k] = arreglo[k];
            }

            int i = izquierda;
            int j = medio + 1;
            int indiceDestino = izquierda;

            while (i <= medio && j <= derecha)
            {
                // <= garantiza estabilidad: conserva el orden relativo ante empates de rendimiento
                if (auxiliar[i].Rendimiento <= auxiliar[j].Rendimiento)
                {
                    arreglo[indiceDestino] = auxiliar[i];
                    i++;
                }
                else
                {
                    arreglo[indiceDestino] = auxiliar[j];
                    j++;
                }

                indiceDestino++;
            }

            while (i <= medio)
            {
                arreglo[indiceDestino] = auxiliar[i];
                i++;
                indiceDestino++;
            }

            while (j <= derecha)
            {
                arreglo[indiceDestino] = auxiliar[j];
                j++;
                indiceDestino++;
            }
        }
    }
}