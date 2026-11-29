using System;
using System.IO;
using System.Text;
using System.Text.Json;
using Infrastructure;
using Xunit;

namespace Infrastructure.Tests
{
    public class RutaLoaderTests
    {
        // Helper para crear y limpiar archivos temporales automáticamente
        private static void EjecutarConArchivoTemporal(string contenido, Action<string> prueba)
        {
            string tempFile = Path.GetTempFileName();
            File.WriteAllText(tempFile, contenido, Encoding.UTF8);

            try
            {
                prueba(tempFile);
            }
            finally
            {
                if (File.Exists(tempFile))
                {
                    File.Delete(tempFile);
                }
            }
        }

        // =========================================================
        // 1. CASOS SIMPLES
        // =========================================================

        [Fact]
        public void Simple_UnaSolaRutaValida_RetornaUnElemento()
        {
            string json = """
            {
              "rutas": [
                { "id": "R01", "origen": "Liberia", "destino": "Cañas", "tiempo": 65 }
              ]
            }
            """;

            EjecutarConArchivoTemporal(json, path =>
            {
                RutaDto[] rutas = RutaLoader.CargarRutas(path);

                Assert.Single(rutas);
                Assert.Equal("R01", rutas[0].Id);
                Assert.Equal("Liberia", rutas[0].Origen);
                Assert.Equal("Cañas", rutas[0].Destino);
                Assert.Equal(65, rutas[0].Tiempo);
            });
        }

        [Fact]
        public void Simple_PropiedadesConMayusculasMixtas_DeserializaCorrectamente()
        {
            string json = """
            {
              "RUTAS": [
                { "ID": "R05", "Origen": "Alajuela", "DESTINO": "San José", "Tiempo": 35 }
              ]
            }
            """;

            EjecutarConArchivoTemporal(json, path =>
            {
                RutaDto[] rutas = RutaLoader.CargarRutas(path);

                Assert.Single(rutas);
                Assert.Equal("R05", rutas[0].Id);
                Assert.Equal("Alajuela", rutas[0].Origen);
                Assert.Equal("San José", rutas[0].Destino);
                Assert.Equal(35, rutas[0].Tiempo);
            });
        }

        // =========================================================
        // 2. CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_RedConMultiplesRutasYTildes_PreservaTodosLosDatos()
        {
            string json = """
            {
              "rutas": [
                { "id": "R01", "origen": "Liberia", "destino": "Cañas", "tiempo": 65 },
                { "id": "R05", "origen": "Alajuela", "destino": "San José", "tiempo": 35 },
                { "id": "R09", "origen": "Cartago", "destino": "Paraíso", "tiempo": 15 },
                { "id": "R11", "origen": "San José", "destino": "Guápiles", "tiempo": 70 },
                { "id": "R13", "origen": "Siquirres", "destino": "Limón", "tiempo": 65 }
              ]
            }
            """;

            EjecutarConArchivoTemporal(json, path =>
            {
                RutaDto[] rutas = RutaLoader.CargarRutas(path);

                Assert.Equal(5, rutas.Length);
                Assert.Equal("Cañas", rutas[0].Destino);
                Assert.Equal("Paraíso", rutas[2].Destino);
                Assert.Equal("Guápiles", rutas[3].Destino);
                Assert.Equal("Limón", rutas[4].Destino);
                Assert.Equal(65, rutas[4].Tiempo);
            });
        }

        // =========================================================
        // 3. CASOS EXTREMOS
        // =========================================================

        [Fact]
        public void Extremo_ListaDeRutasVacia_RetornaArregloVacio()
        {
            string json = """{ "rutas": [] }""";

            EjecutarConArchivoTemporal(json, path =>
            {
                RutaDto[] rutas = RutaLoader.CargarRutas(path);

                Assert.NotNull(rutas);
                Assert.Empty(rutas);
            });
        }

        [Fact]
        public void Extremo_JsonSinPropiedadRutas_RetornaArregloVacio()
        {
            string json = "{}";

            EjecutarConArchivoTemporal(json, path =>
            {
                RutaDto[] rutas = RutaLoader.CargarRutas(path);

                Assert.NotNull(rutas);
                Assert.Empty(rutas);
            });
        }

        [Fact]
        public void Extremo_ArchivoInexistente_LanzaFileNotFoundException()
        {
            string rutaInexistente = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");

            Assert.Throws<FileNotFoundException>(() => RutaLoader.CargarRutas(rutaInexistente));
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Extremo_RutaVaciaOEspacios_LanzaFileNotFoundException(string rutaInvalida)
        {
            Assert.Throws<FileNotFoundException>(() => RutaLoader.CargarRutas(rutaInvalida));
        }

        [Fact]
        public void Extremo_JsonMalFormado_LanzaJsonException()
        {
            string jsonCorrupto = """{ "rutas": [ { "id": "R01", "origen": "Liberia" """;

            EjecutarConArchivoTemporal(jsonCorrupto, path =>
            {
                Assert.Throws<JsonException>(() => RutaLoader.CargarRutas(path));
            });
        }

        [Fact]
        public void Extremo_ArchivoCompletamenteVacio_LanzaJsonException()
        {
            EjecutarConArchivoTemporal(string.Empty, path =>
            {
                Assert.Throws<JsonException>(() => RutaLoader.CargarRutas(path));
            });
        }

        [Fact]
        public void Extremo_TiemposLimiteYCargaMasiva_DeserializaSinErrores()
        {
            const int cantidad = 1000;
            var sb = new StringBuilder();
            sb.Append("""{ "rutas": [""");

            for (int i = 0; i < cantidad; i++)
            {
                int tiempo = i == 0 ? 0 : (i == cantidad - 1 ? int.MaxValue : i);
                sb.Append($$"""{ "id": "R{{i}}", "origen": "Nodo{{i}}", "destino": "Nodo{{i + 1}}", "tiempo": {{tiempo}} }""");
                if (i < cantidad - 1) sb.Append(',');
            }

            sb.Append("] }");

            EjecutarConArchivoTemporal(sb.ToString(), path =>
            {
                RutaDto[] rutas = RutaLoader.CargarRutas(path);

                Assert.Equal(cantidad, rutas.Length);
                Assert.Equal(0, rutas[0].Tiempo);
                Assert.Equal(int.MaxValue, rutas[cantidad - 1].Tiempo);
            });
        }
    }
}