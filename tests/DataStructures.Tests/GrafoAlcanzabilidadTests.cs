using System;
using DataStructures;
using Xunit;

namespace DataStructures.Tests
{
    public class GrafoAlcanzabilidadTests
    {
        private static GrafoMatrizAdyacencia CrearRedCostaRica()
        {
            var grafo = new GrafoMatrizAdyacencia(13);

            // Componente principal (Valle Central, Pacífico Central, Caribe)
            grafo.AgregarArista("Puntarenas", "Orotina", 45);
            grafo.AgregarArista("Puntarenas", "Alajuela", 80);
            grafo.AgregarArista("Orotina", "Alajuela", 55);
            grafo.AgregarArista("Alajuela", "San José", 35);
            grafo.AgregarArista("Alajuela", "Heredia", 20);
            grafo.AgregarArista("San José", "Heredia", 20);
            grafo.AgregarArista("San José", "Cartago", 45);
            grafo.AgregarArista("Cartago", "Paraíso", 15);
            grafo.AgregarArista("Paraíso", "Turrialba", 45);
            grafo.AgregarArista("San José", "Guápiles", 70);
            grafo.AgregarArista("Guápiles", "Siquirres", 55);
            grafo.AgregarArista("Siquirres", "Limón", 65);
            grafo.AgregarArista("Turrialba", "Limón", 75);
            grafo.AgregarArista("Guápiles", "Turrialba", 80);

            // Componente desconectado (Guanacaste)
            grafo.AgregarArista("Liberia", "Cañas", 65);

            return grafo;
        }

        // =========================================================
        // 1. CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_ConexionDirecta_RetornaTrue()
        {
            var grafo = CrearRedCostaRica();

            Assert.True(grafo.EsAlcanzable("San José", "Cartago"));
            Assert.True(grafo.EsAlcanzable("Cartago", "San José")); // Grafo bidireccional
        }

        [Fact]
        public void Comun_ConexionMultisalto_RetornaTrue()
        {
            var grafo = CrearRedCostaRica();

            // Puntarenas -> Alajuela -> San José -> Guápiles -> Siquirres -> Limón
            Assert.True(grafo.EsAlcanzable("Puntarenas", "Limón"));
            Assert.True(grafo.EsAlcanzable("Limón", "Puntarenas"));
        }

        [Fact]
        public void Comun_ComponentesDesconectados_RetornaFalse()
        {
            var grafo = CrearRedCostaRica();

            // Guanacaste está aislado del resto de la red
            Assert.False(grafo.EsAlcanzable("Liberia", "San José"));
            Assert.False(grafo.EsAlcanzable("Cañas", "Limón"));
            Assert.False(grafo.EsAlcanzable("San José", "Liberia"));
        }

        [Fact]
        public void Comun_SobrecargaPorIndice_ValidaCaminoCorrectamente()
        {
            var grafo = CrearRedCostaRica();

            int idxPuntarenas = grafo.ObtenerIndiceVertice("Puntarenas");
            int idxLimon = grafo.ObtenerIndiceVertice("Limón");
            int idxLiberia = grafo.ObtenerIndiceVertice("Liberia");

            Assert.True(grafo.EsAlcanzable(idxPuntarenas, idxLimon));
            Assert.False(grafo.EsAlcanzable(idxLiberia, idxLimon));
        }

        // =========================================================
        // 2. CASOS EXTREMOS
        // =========================================================

        [Fact]
        public void Extremo_MismoOrigenYDestino_RetornaTrue()
        {
            var grafo = CrearRedCostaRica();

            Assert.True(grafo.EsAlcanzable("San José", "San José"));

            int idxLiberia = grafo.ObtenerIndiceVertice("Liberia");
            Assert.True(grafo.EsAlcanzable(idxLiberia, idxLiberia));
        }

        [Fact]
        public void Extremo_GrafoConCiclos_NoEntraEnBucleInfinito()
        {
            // Ciclo cerrado: A - B - C - A, aislado de D
            var grafo = new GrafoMatrizAdyacencia(4);
            grafo.AgregarArista("A", "B", 10);
            grafo.AgregarArista("B", "C", 15);
            grafo.AgregarArista("C", "A", 20);
            grafo.AgregarVertice("D");

            Assert.True(grafo.EsAlcanzable("A", "C"));
            Assert.False(grafo.EsAlcanzable("A", "D"));
        }

        [Fact]
        public void Extremo_GrafoVacio_RetornaFalse()
        {
            var grafo = new GrafoMatrizAdyacencia(0);

            Assert.False(grafo.EsAlcanzable("San José", "Cartago"));
            Assert.False(grafo.EsAlcanzable(0, 0));
        }

        [Theory]
        [InlineData(null, "Cartago")]
        [InlineData("San José", null)]
        [InlineData("", "Cartago")]
        [InlineData("   ", "   ")]
        [InlineData("Inexistente", "Cartago")]
        [InlineData("San José", "Inexistente")]
        public void Extremo_NombresNulosVaciosOInexistentes_RetornaFalse(string? origen, string? destino)
        {
            var grafo = CrearRedCostaRica();

            Assert.False(grafo.EsAlcanzable(origen!, destino!));
        }

        [Theory]
        [InlineData(-1, 0)]
        [InlineData(0, -1)]
        [InlineData(0, 99)]
        [InlineData(99, 0)]
        public void Extremo_IndicesFueraDeRango_RetornaFalse(int indiceOrigen, int indiceDestino)
        {
            var grafo = CrearRedCostaRica();

            Assert.False(grafo.EsAlcanzable(indiceOrigen, indiceDestino));
        }
    }
}