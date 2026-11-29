using System;
using DataStructures;
using Xunit;

namespace DataStructures.Tests
{
    public class GrafoMatrizAdyacenciaTests
    {
        // =========================================================
        // 1. CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_AgregarArista_CreaVerticesYAsignaPesosSimetricos()
        {
            // Arrange
            var grafo = new GrafoMatrizAdyacencia(3);

            // Act
            grafo.AgregarArista("San José", "Cartago", 45);
            grafo.AgregarArista("San José", "Heredia", 20);

            // Assert
            int idxSJ = grafo.ObtenerIndiceVertice("San José");
            int idxCartago = grafo.ObtenerIndiceVertice("Cartago");
            int idxHeredia = grafo.ObtenerIndiceVertice("Heredia");
            var matriz = grafo.ObtenerMatriz();

            Assert.Equal(3, grafo.TotalVertices);
            Assert.Equal(45, matriz[idxSJ, idxCartago]);
            Assert.Equal(45, matriz[idxCartago, idxSJ]); // Simetría (no dirigido)
            Assert.Equal(20, matriz[idxSJ, idxHeredia]);
            Assert.Equal(20, matriz[idxHeredia, idxSJ]);
            Assert.Equal(0, matriz[idxSJ, idxSJ]);       // Diagonal en 0
        }

        [Fact]
        public void Comun_VerticesSinConexionDirecta_MantienenValorInfinito()
        {
            // Arrange
            var grafo = new GrafoMatrizAdyacencia(3);
            grafo.AgregarArista("Alajuela", "San José", 35);
            grafo.AgregarArista("San José", "Cartago", 45);

            // Act
            int idxAlajuela = grafo.ObtenerIndiceVertice("Alajuela");
            int idxCartago = grafo.ObtenerIndiceVertice("Cartago");
            var matriz = grafo.ObtenerMatriz();

            // Assert: Alajuela y Cartago no tienen arista directa
            Assert.True(matriz[idxAlajuela, idxCartago] > 100000);
            Assert.True(matriz[idxCartago, idxAlajuela] > 100000);
        }

        // =========================================================
        // 2. CASOS EXTREMOS
        // =========================================================

        [Fact]
        public void Extremo_GrafoCapacidadCero_SeInicializaSinErrores()
        {
            var grafo = new GrafoMatrizAdyacencia(0);

            Assert.Equal(0, grafo.TotalVertices);
            Assert.Equal(-1, grafo.ObtenerIndiceVertice("San José"));
        }

        [Fact]
        public void Extremo_AgregarVerticeDuplicado_NoIncrementaTotalNiDuplicaIndice()
        {
            var grafo = new GrafoMatrizAdyacencia(2);

            int idx1 = grafo.AgregarVertice("Limón");
            int idx2 = grafo.AgregarVertice("Limón");

            Assert.Equal(idx1, idx2);
            Assert.Equal(1, grafo.TotalVertices);
        }

        [Fact]
        public void Extremo_SuperarCapacidadMaxima_LanzaInvalidOperationException()
        {
            var grafo = new GrafoMatrizAdyacencia(2);
            grafo.AgregarVertice("Liberia");
            grafo.AgregarVertice("Cañas");

            Assert.Throws<InvalidOperationException>(() => grafo.AgregarVertice("Puntarenas"));
        }

        [Fact]
        public void Extremo_ConsultarVerticeInexistente_RetornaMenosUno()
        {
            var grafo = new GrafoMatrizAdyacencia(2);
            grafo.AgregarVertice("Liberia");

            Assert.Equal(-1, grafo.ObtenerIndiceVertice("Guápiles"));
        }
    }
}

        [Fact]
        public void Comun_VerticesSinConexionDirecta_MantienenValorInfinito()
        {
            // Arrange
            var grafo = new GrafoMatrizAdyacencia(3);
            grafo.AgregarArista("Alajuela", "San José", 35);
            grafo.AgregarArista("San José", "Cartago", 45);

            // Act
            int idxAlajuela = grafo.ObtenerIndiceVertice("Alajuela");
            int idxCartago = grafo.ObtenerIndiceVertice("Cartago");
            var matriz = grafo.ObtenerMatriz();

            // Assert: Alajuela y Cartago no tienen arista directa
            Assert.True(matriz[idxAlajuela, idxCartago] > 100000);
            Assert.True(matriz[idxCartago, idxAlajuela] > 100000);
        }

        // =========================================================
        // 2. CASOS EXTREMOS
        // =========================================================

        [Fact]
        public void Extremo_GrafoCapacidadCero_SeInicializaSinErrores()
        {
            var grafo = new GrafoMatrizAdyacencia(0);

            Assert.Equal(0, grafo.TotalVertices);
            Assert.Equal(-1, grafo.ObtenerIndiceVertice("San José"));
        }

        [Fact]
        public void Extremo_AgregarVerticeDuplicado_NoIncrementaTotalNiDuplicaIndice()
        {
            var grafo = new GrafoMatrizAdyacencia(2);

            int idx1 = grafo.AgregarVertice("Limón");
            int idx2 = grafo.AgregarVertice("Limón");

            Assert.Equal(idx1, idx2);
            Assert.Equal(1, grafo.TotalVertices);
        }

        [Fact]
        public void Extremo_SuperarCapacidadMaxima_LanzaInvalidOperationException()
        {
            var grafo = new GrafoMatrizAdyacencia(2);
            grafo.AgregarVertice("Liberia");
            grafo.AgregarVertice("Cañas");

            Assert.Throws<InvalidOperationException>(() => grafo.AgregarVertice("Puntarenas"));
        }

        [Fact]
        public void Extremo_ConsultarVerticeInexistente_RetornaMenosUno()
        {
            var grafo = new GrafoMatrizAdyacencia(2);
            grafo.AgregarVertice("Liberia");

            Assert.Equal(-1, grafo.ObtenerIndiceVertice("Guápiles"));
        }
    }
}