namespace DataStructures
{
    public class GrafoMatrizAdyacencia
    {
        private string[] vertices;     // Arreglo nativo para almacenar los nombres de las sedes/puntos
        private int[,] matrizAdyacencia; // Matriz bidimensional nativa para los tiempos (pesos)
        private int capacidad;         // Número máximo de vértices
        private int totalVertices;     // Contador actual de vértices agregados
        private const int Infinito = 999999; // Representa ausencia de ruta directa

        public GrafoMatrizAdyacencia(int capacidadMaxima)
        {
            capacidad = capacidadMaxima;
            totalVertices = 0;
            vertices = new string[capacidad];
            matrizAdyacencia = new int[capacidad, capacidad];

            // Inicializar la matriz con "infinito" en las aristas y 0 en la diagonal
            for (int i = 0; i < capacidad; i++)
            {
                for (int j = 0; j < capacidad; j++)
                {
                    matrizAdyacencia[i, j] = (i == j) ? 0 : Infinito;
                }
            }
        }

        // Método para agregar un vértice si no existe
        public int AgregarVertice(string nombre)
        {
            int index = ObtenerIndiceVertice(nombre);
            if (index != -1) return index; // Ya existe

            if (totalVertices >= capacidad)
            {
                throw new InvalidOperationException("Se ha superado la capacidad máxima de vértices del grafo.");
            }

            vertices[totalVertices] = nombre;
            totalVertices++;
            return totalVertices - 1;
        }

        public int ObtenerIndiceVertice(string nombre)
        {
            for (int i = 0; i < totalVertices; i++)
            {
                if (vertices[i] == nombre) return i;
            }
            return -1;
        }

        // Agregar arista bidireccional (grafo no dirigido)
        public void AgregarArista(string origen, string destino, int tiempo)
        {
            int u = AgregarVertice(origen);
            int v = AgregarVertice(destino);

            matrizAdyacencia[u, v] = tiempo;
            matrizAdyacencia[v, u] = tiempo; // Al ser no dirigido, se asigna en ambas direcciones
        }

        public int[,] ObtenerMatriz() => matrizAdyacencia;
        public string[] ObtenerVertices() => vertices;
        public int TotalVertices => totalVertices;
    }
}