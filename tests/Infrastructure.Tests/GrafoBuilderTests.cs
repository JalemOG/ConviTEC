using System;
using DataStructures;
using Infrastructure;
using Xunit;

namespace Infrastructure.Tests
{
    public class GrafoBuilderTests
    {
        // =========================================================
        // 1. CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_RedCompletaCostaRica_Construye13VerticesYComponenteAislado()
        {
            // Arrange: Las 15 rutas oficiales del mapa de ConviTEC
            RutaDto[] rutas =
            [
                new() { Id = "R01", Origen = "Liberia", Destino = "Cañas", Tiempo = 65 },
                new() { Id = "R02", Origen = "Puntarenas", Destino = "Orotina", Tiempo = 45 },
                new() { Id = "R03", Origen = "Puntarenas", Destino = "Alajuela", Tiempo = 80 },
                new() { Id = "R04", Origen = "Orotina", Destino = "Alajuela", Tiempo = 55 },
                new() { Id = "R05", Origen = "Alajuela", Destino = "San José", Tiempo = 35 },
                new() { Id = "R06", Origen = "Alajuela", Destino = "Heredia", Tiempo = 20 },
                new() { Id = "R07", Origen = "San José", Destino = "Heredia", Tiempo = 20 },
                new() { Id = "R08", Origen = "San José", Destino = "Cartago", Tiempo = 45 },
                new() { Id = "R09", Origen = "Cartago", Destino = "Paraíso", Tiempo = 15 },
                new() { Id = "R10", Origen = "Paraíso", Destino = "Turrialba", Tiempo = 45 },
                new() { Id = "R11", Origen = "San José", Destino = "Guápiles", Tiempo = 70 },
                new() { Id = "R12", Origen = "Guápiles", Destino = "Siquirres", Tiempo = 55 },
                new() { Id = "R13", Origen = "Siquirres", Destino = "Limón", Tiempo = 65 },
                new() { Id = "R14", Origen = "Turrialba", Destino = "Limón", Tiempo = 75 },
                new() { Id = "R15", Origen = "Guápiles", Destino = "Turrialba", Tiempo = 80 }
            ];

            // Act
            GrafoMatrizAdyacencia grafo = GrafoBuilder.ConstruirDesdeRutas(rutas);
            var matriz = grafo.ObtenerMatriz();

            // Assert: Exactamente 13 ubicaciones únicas
            Assert.Equal(13, grafo.TotalVertices);

            int idxLiberia = grafo.ObtenerIndiceVertice("Liberia");
            int idxCanas = grafo.ObtenerIndiceVertice("Cañas");
            int idxSanJose = grafo.ObtenerIndiceVertice("San José");
            int idxLimon = grafo.ObtenerIndiceVertice("Limón");

            // Verificar conexión interna en Guanacaste
            Assert.Equal(65, matriz[idxLiberia, idxCanas]);
            Assert.Equal(65, matriz[idxCanas, idxLiberia]);

            // Verificar aislamiento de Guanacaste respecto al resto del país
            Assert.True(matriz[idxLiberia, idxSanJose] > 100000);
            Assert.True(matriz[idxCanas, idxLimon] > 100000);
        }

        [Fact]
        public void Comun_NombresConEspaciosAlrededor_SonNormalizadosConTrim()
        {
            RutaDto[] rutas =
            [
                new() { Id = "R01", Origen = "  San José  ", Destino = " Cartago", Tiempo = 45 }
            ];

            GrafoMatrizAdyacencia grafo = GrafoBuilder.ConstruirDesdeRutas(rutas);

            Assert.Equal(2, grafo.TotalVertices);
            Assert.NotEqual(-1, grafo.ObtenerIndiceVertice("San José"));
            Assert.NotEqual(-1, grafo.ObtenerIndiceVertice("Cartago"));
        }

        // =========================================================
        // 2. CASOS EXTREMOS
        // =========================================================

        [Fact]
        public void Extremo_ArregloNuloOVacio_RetornaGrafoVacioSinExcepcion()
        {
            GrafoMatrizAdyacencia grafoNulo = GrafoBuilder.ConstruirDesdeRutas(null!);
            GrafoMatrizAdyacencia grafoVacio = GrafoBuilder.ConstruirDesdeRutas([]);

            Assert.Equal(0, grafoNulo.TotalVertices);
            Assert.Equal(0, grafoVacio.TotalVertices);
        }

        [Fact]
        public void Extremo_ArregloConElementosNulosIntercalados_IgnoraNulosYConstruye()
        {
            RutaDto[] rutas =
            [
                null!,
                new() { Id = "R01", Origen = "Liberia", Destino = "Cañas", Tiempo = 65 },
                null!
            ];

            GrafoMatrizAdyacencia grafo = GrafoBuilder.ConstruirDesdeRutas(rutas);

            Assert.Equal(2, grafo.TotalVertices);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-15)]
        public void Extremo_TiempoCeroONegativo_LanzaArgumentException(int tiempoInvalido)
        {
            RutaDto[] rutas =
            [
                new() { Id = "R99", Origen = "San José", Destino = "Alajuela", Tiempo = tiempoInvalido }
            ];

            Assert.Throws<ArgumentException>(() => GrafoBuilder.ConstruirDesdeRutas(rutas));
        }

        [Theory]
        [InlineData("", "Cartago")]
        [InlineData("San José", "   ")]
        [InlineData(null, "Limón")]
        public void Extremo_OrigenODestinoVacioONulo_LanzaArgumentException(string? origen, string? destino)
        {
            RutaDto[] rutas =
            [
                new() { Id = "R99", Origen = origen!, Destino = destino!, Tiempo = 30 }
            ];

            Assert.Throws<ArgumentException>(() => GrafoBuilder.ConstruirDesdeRutas(rutas));
        }
    }
}