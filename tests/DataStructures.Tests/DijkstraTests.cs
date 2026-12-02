using System;
using DataStructures;
using Xunit;

namespace DataStructures.Tests
{
    public class DijkstraTests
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
        // 1. CASOS SIMPLES
        // =========================================================

        [Fact]
        public void Simple_OrigenIgualADestino_DistanciaCeroYCaminoTrivial()
        {
            var grafo = CrearRedCostaRica();
            var dijkstra = new Dijkstra();

            ResultadoDijkstra resultado = dijkstra.CalcularDesde(grafo, "San José");
            int idxSanJose = grafo.ObtenerIndiceVertice("San José");

            Assert.Equal(idxSanJose, resultado.IndiceOrigen);
            Assert.True(resultado.EsAlcanzable(idxSanJose));
            Assert.Equal(0, resultado.ObtenerDistancia(idxSanJose));

            int[] camino = resultado.ReconstruirCamino(idxSanJose);
            Assert.Single(camino);
            Assert.Equal(idxSanJose, camino[0]);
        }

        [Fact]
        public void Simple_AristaDirecta_RetornaTiempoExacto()
        {
            var grafo = CrearRedCostaRica();
            var dijkstra = new Dijkstra();

            ResultadoDijkstra resultado = dijkstra.CalcularDesde(grafo, "Cartago");
            int idxParaiso = grafo.ObtenerIndiceVertice("Paraíso");

            Assert.True(resultado.EsAlcanzable(idxParaiso));
            Assert.Equal(15, resultado.ObtenerDistancia(idxParaiso));
        }

        // =========================================================
        // 2. CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_CaminoOptimoMultisalto_EligeMenorTiempoYReconstruyeRuta()
        {
            // Desde Puntarenas hacia Limón por Turrialba:
            // Puntarenas -> Alajuela (80) -> San José (35) -> Cartago (45) -> Paraíso (15) -> Turrialba (45) -> Limón (75) = 295 min
            var grafo = CrearRedCostaRica();
            var dijkstra = new Dijkstra();

            ResultadoDijkstra resultado = dijkstra.CalcularDesde(grafo, "Puntarenas");

            int idxPuntarenas = grafo.ObtenerIndiceVertice("Puntarenas");
            int idxAlajuela = grafo.ObtenerIndiceVertice("Alajuela");
            int idxSanJose = grafo.ObtenerIndiceVertice("San José");
            int idxCartago = grafo.ObtenerIndiceVertice("Cartago");
            int idxParaiso = grafo.ObtenerIndiceVertice("Paraíso");
            int idxTurrialba = grafo.ObtenerIndiceVertice("Turrialba");
            int idxLimon = grafo.ObtenerIndiceVertice("Limón");

            Assert.True(resultado.EsAlcanzable(idxLimon));
            Assert.Equal(295, resultado.ObtenerDistancia(idxLimon));

            int[] camino = resultado.ReconstruirCamino(idxLimon);
            Assert.Equal(
                [idxPuntarenas, idxAlajuela, idxSanJose, idxCartago, idxParaiso, idxTurrialba, idxLimon],
                camino);
        }

        [Fact]
        public void Comun_PrefiereDesvioMasCortoSobreConexionDirectaCara()
        {
            // Camino directo A -> C cuesta 100; desvío A -> B (10) -> C (15) cuesta 25
            var grafo = new GrafoMatrizAdyacencia(3);
            grafo.AgregarArista("A", "C", 100);
            grafo.AgregarArista("A", "B", 10);
            grafo.AgregarArista("B", "C", 15);

            var dijkstra = new Dijkstra();
            ResultadoDijkstra resultado = dijkstra.CalcularDesde(grafo, "A");

            int idxA = grafo.ObtenerIndiceVertice("A");
            int idxB = grafo.ObtenerIndiceVertice("B");
            int idxC = grafo.ObtenerIndiceVertice("C");

            Assert.Equal(25, resultado.ObtenerDistancia(idxC));
            Assert.Equal([idxA, idxB, idxC], resultado.ReconstruirCamino(idxC));
        }

        [Fact]
        public void Comun_DestinosPendientesConCorteTemprano_ResuelvePendientesCorrectamente()
        {
            var grafo = CrearRedCostaRica();
            var dijkstra = new Dijkstra();

            int idxHeredia = grafo.ObtenerIndiceVertice("Heredia");
            int idxCartago = grafo.ObtenerIndiceVertice("Cartago");
            Assert.NotEqual(-1, idxHeredia);
            Assert.NotEqual(-1, idxCartago);

            int[] pendientes = [idxHeredia, idxCartago];

            ResultadoDijkstra resultado = dijkstra.CalcularDesde(grafo, "San José", pendientes);

            Assert.True(resultado.EsAlcanzable(idxHeredia));
            Assert.Equal(20, resultado.ObtenerDistancia(idxHeredia));

            Assert.True(resultado.EsAlcanzable(idxCartago));
            Assert.Equal(45, resultado.ObtenerDistancia(idxCartago));
        }

        // =========================================================
        // 3. CASOS EXTREMOS
        // =========================================================

        [Fact]
        public void Extremo_ComponenteAisladoGuanacaste_DestinoNoAlcanzable()
        {
            var grafo = CrearRedCostaRica();
            var dijkstra = new Dijkstra();

            ResultadoDijkstra resultado = dijkstra.CalcularDesde(grafo, "San José");
            int idxLiberia = grafo.ObtenerIndiceVertice("Liberia");
            int idxCanas = grafo.ObtenerIndiceVertice("Cañas");

            Assert.False(resultado.EsAlcanzable(idxLiberia));
            Assert.False(resultado.EsAlcanzable(idxCanas));
            Assert.Equal(resultado.ValorInfinito, resultado.ObtenerDistancia(idxLiberia));
            Assert.Empty(resultado.ReconstruirCamino(idxLiberia));
        }

        [Fact]
        public void Extremo_GrafoConCiclosYEmpates_NoEntraEnBucleYCalculaMinimo()
        {
            var grafo = new GrafoMatrizAdyacencia(4);
            grafo.AgregarArista("A", "B", 4);
            grafo.AgregarArista("B", "C", 3);
            grafo.AgregarArista("C", "A", 5);
            grafo.AgregarArista("B", "D", 6);
            grafo.AgregarArista("C", "D", 3);

            var dijkstra = new Dijkstra();
            ResultadoDijkstra resultado = dijkstra.CalcularDesde(grafo, "A");

            int idxD = grafo.ObtenerIndiceVertice("D");
            Assert.True(resultado.EsAlcanzable(idxD));
            Assert.Equal(8, resultado.ObtenerDistancia(idxD));
        }

        [Fact]
        public void Extremo_PesosGrandesCercanosAInfinito_EvitaOverflow()
        {
            int[,] matriz = new int[3, 3];
            int infinito = 1000000;

            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 3; j++)
                {
                    matriz[i, j] = (i == j) ? 0 : infinito;
                }
            }

            matriz[0, 1] = infinito - 5;
            matriz[1, 0] = infinito - 5;
            matriz[1, 2] = 100;
            matriz[2, 1] = 100;

            var dijkstra = new Dijkstra();
            ResultadoDijkstra resultado = dijkstra.CalcularDesdeIndices(matriz, 3, 0, infinito);
            Assert.Equal(infinito - 5, resultado.ObtenerDistancia(1));
            Assert.False(resultado.EsAlcanzable(2));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("CiudadInexistente")]
        public void Extremo_OrigenInvalidoONoExistente_LanzaArgumentException(string? origenInvalido)
        {
            var grafo = CrearRedCostaRica();
            var dijkstra = new Dijkstra();

            Assert.Throws<ArgumentException>(() => dijkstra.CalcularDesde(grafo, origenInvalido!));
        }

        [Fact]
        public void Extremo_GrafoNuloOIndiceFueraDeRango_LanzaExcepcionAdecuada()
        {
            var grafo = CrearRedCostaRica();
            var dijkstra = new Dijkstra();

            Assert.Throws<ArgumentNullException>(() => dijkstra.CalcularDesde(null!, "San José"));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                dijkstra.CalcularDesdeIndices(grafo.ObtenerMatriz(), grafo.TotalVertices, -1, 999999));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                dijkstra.CalcularDesdeIndices(grafo.ObtenerMatriz(), grafo.TotalVertices, 99, 999999));
        }
    }
}
