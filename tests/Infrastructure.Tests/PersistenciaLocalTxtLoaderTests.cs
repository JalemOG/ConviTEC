using System;
using System.IO;
using System.Text;
using Infrastructure;
using Xunit;

namespace Infrastructure.Tests
{
    public class PersistenciaLocalTxtLoaderTests
    {
        private static string CrearDirectorioTemporal()
        {
            string dir = Path.Combine(Path.GetTempPath(), "convitec_txt_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static void LimpiarDirectorio(string dir)
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, recursive: true);
            }
        }

        // =========================================================
        // 1. CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_CargarInventarioPedidosYVentasValidos_ParseaTodosLosCampos()
        {
            string dir = CrearDirectorioTemporal();
            try
            {
                File.WriteAllText(
                    Path.Combine(dir, PersistenciaLocalTxtLoader.NombreArchivoInventario),
                    "P001|Café Tarrazú|Grano molido 500g|Bebidas|4000.00|50|5\n" +
                    "P002|Refresco Cola|Lata 355ml|Bebidas|950.50|120|0\n",
                    Encoding.UTF8);

                File.WriteAllText(
                    Path.Combine(dir, PersistenciaLocalTxtLoader.NombreArchivoPedidos),
                    "PED-001|2026-12-02T10:30:00.0000000-06:00|SEDE-SJ|Cartago|Pendiente||SEDE-SJ,SEDE-AL|P001:Café Tarrazú:Grano molido 500g:Bebidas:2:4000.00;P002:Refresco Cola:Lata 355ml:Bebidas:4:950.50\n" +
                    "PED-002|2026-12-01T09:15:00.0000000-06:00|SEDE-SJ|Heredia|Entregado|25|SEDE-SJ|P001:Café Tarrazú:Grano molido 500g:Bebidas:1:4000.00\n",
                    Encoding.UTF8);

                File.WriteAllText(
                    Path.Combine(dir, PersistenciaLocalTxtLoader.NombreArchivoVentas),
                    "VTA-001|PED-002|2026-12-01T09:40:00.0000000-06:00|SEDE-SJ|Heredia|25|4000.00|P001:Café Tarrazú:Grano molido 500g:Bebidas:1:4000.00\n",
                    Encoding.UTF8);

                DatosSedeLocalDto datos = PersistenciaLocalTxtLoader.CargarDatosSede(dir, "SEDE-SJ");

                Assert.Equal("SEDE-SJ", datos.CodigoSede);
                Assert.Equal(2, datos.Inventario.Length);
                Assert.Equal("P001", datos.Inventario[0].CodigoProducto);
                Assert.Equal(4000.00m, datos.Inventario[0].Precio);
                Assert.Equal(50, datos.Inventario[0].CantidadDisponible);
                Assert.Equal(5, datos.Inventario[0].CantidadReservada);

                Assert.Equal(2, datos.Pedidos.Length);
                Assert.Equal("PED-001", datos.Pedidos[0].IdPedido);
                Assert.Null(datos.Pedidos[0].MinutosTraslado);
                Assert.Equal(2, datos.Pedidos[0].SedesInvolucradas.Length);
                Assert.Equal(2, datos.Pedidos[0].Items.Length);
                Assert.Equal(950.50m, datos.Pedidos[0].Items[1].PrecioUnitario);

                Assert.Equal("PED-002", datos.Pedidos[1].IdPedido);
                Assert.Equal(25, datos.Pedidos[1].MinutosTraslado);

                Assert.Single(datos.Ventas);
                Assert.Equal("VTA-001", datos.Ventas[0].IdVenta);
                Assert.Equal("PED-002", datos.Ventas[0].IdPedido);
                Assert.Equal(4000.00m, datos.Ventas[0].MontoTotal);
            }
            finally
            {
                LimpiarDirectorio(dir);
            }
        }

        // =========================================================
        // 2. CASOS EXTREMOS
        // =========================================================

        [Fact]
        public void Extremo_ArchivosInexistentesOVaciosConLineasEnBlanco_RetornaArreglosVacios()
        {
            string dir = CrearDirectorioTemporal();
            try
            {
                // Primera ejecución: no existe ningún archivo
                DatosSedeLocalDto primeraEjecucion = PersistenciaLocalTxtLoader.CargarDatosSede(dir, "SEDE-AL");
                Assert.Empty(primeraEjecucion.Inventario);
                Assert.Empty(primeraEjecucion.Pedidos);
                Assert.Empty(primeraEjecucion.Ventas);

                // Archivos existentes pero vacíos o solo con líneas en blanco
                File.WriteAllText(Path.Combine(dir, PersistenciaLocalTxtLoader.NombreArchivoInventario), "   \n\r\n", Encoding.UTF8);
                File.WriteAllText(Path.Combine(dir, PersistenciaLocalTxtLoader.NombreArchivoPedidos), string.Empty, Encoding.UTF8);

                DatosSedeLocalDto segundaEjecucion = PersistenciaLocalTxtLoader.CargarDatosSede(dir, "SEDE-AL");
                Assert.Empty(segundaEjecucion.Inventario);
                Assert.Empty(segundaEjecucion.Pedidos);
            }
            finally
            {
                LimpiarDirectorio(dir);
            }
        }

        [Fact]
        public void Extremo_LineaCorruptaEnInventarioPedidosOVentas_LanzaFormatException()
        {
            string dir = CrearDirectorioTemporal();
            try
            {
                string rutaInv = Path.Combine(dir, PersistenciaLocalTxtLoader.NombreArchivoInventario);
                File.WriteAllText(rutaInv, "P001|Café|Desc|Bebidas|NO_ES_NUMERO|10|0\n", Encoding.UTF8);
                Assert.Throws<FormatException>(() => PersistenciaLocalTxtLoader.CargarInventario(rutaInv));

                string rutaPed = Path.Combine(dir, PersistenciaLocalTxtLoader.NombreArchivoPedidos);
                File.WriteAllText(rutaPed, "PED-1|FECHA_INVALIDA|SEDE-SJ|Cartago|Pendiente||SEDE-SJ|P001:Café:Desc:Bebidas:1:1000\n", Encoding.UTF8);
                Assert.Throws<FormatException>(() => PersistenciaLocalTxtLoader.CargarPedidos(rutaPed));

                string rutaVta = Path.Combine(dir, PersistenciaLocalTxtLoader.NombreArchivoVentas);
                File.WriteAllText(rutaVta, "VTA-1|PED-1|2026-12-01T10:00:00Z|SEDE-SJ|Cartago|15|-500|P001:Café:Desc:Bebidas:1:1000\n", Encoding.UTF8);
                Assert.Throws<FormatException>(() => PersistenciaLocalTxtLoader.CargarVentas(rutaVta));
            }
            finally
            {
                LimpiarDirectorio(dir);
            }
        }

        [Theory]
        [InlineData(null, "SEDE-SJ")]
        [InlineData("   ", "SEDE-SJ")]
        [InlineData("C:/temp/sede", null)]
        [InlineData("C:/temp/sede", "   ")]
        public void Extremo_ParametrosInvalidosEnCargarDatosSede_LanzaArgumentException(string? dir, string? sede)
        {
            Assert.Throws<ArgumentException>(() => PersistenciaLocalTxtLoader.CargarDatosSede(dir!, sede!));
        }
    }
}