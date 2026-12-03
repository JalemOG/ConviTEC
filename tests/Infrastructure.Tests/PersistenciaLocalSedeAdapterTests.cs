using System;
using System.IO;
using System.Text;
using Core;
using Infrastructure;
using Xunit;

namespace Infrastructure.Tests
{
    public class PersistenciaLocalSedeAdapterTests
    {
        private static string CrearCarpetaBaseTemporal()
        {
            string dir = Path.Combine(Path.GetTempPath(), "convitec_adapter_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static void LimpiarCarpeta(string dir)
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, recursive: true);
            }
        }

        // =========================================================
        // 1. CASOS COMUNES Y DE INTEGRACIÓN
        // =========================================================

        [Fact]
        public void Comun_CargarYReconstruirSedeDesdeArchivosTxt_ReconstruyeTodoElEstadoDeLaSede()
        {
            string baseDir = CrearCarpetaBaseTemporal();
            string sedeSjDir = Path.Combine(baseDir, "SEDE-SJ");
            Directory.CreateDirectory(sedeSjDir);

            try
            {
                File.WriteAllText(
                    Path.Combine(sedeSjDir, "inventario.txt"),
                    "P001|Café Tarrazú|Grano molido 500g|Bebidas|4000.00|40|8\n",
                    Encoding.UTF8);

                File.WriteAllText(
                    Path.Combine(sedeSjDir, "pedidos.txt"),
                    "PED-10|2026-12-02T11:00:00.0000000-06:00|SEDE-SJ|Cartago|Pendiente||SEDE-SJ|P001:Café Tarrazú:Grano molido 500g:Bebidas:3:4000.00\n" +
                    "PED-11|2026-12-02T09:00:00.0000000-06:00|SEDE-SJ|Paraíso|Entregado|15|SEDE-SJ|P001:Café Tarrazú:Grano molido 500g:Bebidas:5:4000.00\n",
                    Encoding.UTF8);

                File.WriteAllText(
                    Path.Combine(sedeSjDir, "ventas.txt"),
                    "VTA-10|PED-11|2026-12-02T09:15:00.0000000-06:00|SEDE-SJ|Paraíso|15|20000.00|P001:Café Tarrazú:Grano molido 500g:Bebidas:5:4000.00\n",
                    Encoding.UTF8);

                var adaptador = new PersistenciaLocalSedeAdapter();
                EstadoSedeReconstruido estado = adaptador.CargarYReconstruirSede(sedeSjDir, "SEDE-SJ");

                Assert.Equal("SEDE-SJ", estado.CodigoSede);
                Assert.Single(estado.InventarioLocal.ObtenerListadoInventario());
                Assert.Equal(2, estado.HistorialPedidos.Cantidad);
                Assert.Equal(1, estado.PedidosPendientes.Cantidad);
                Assert.Equal("PED-10", estado.PedidosPendientes.ObtenerPrimero().Id);
                Assert.Equal(1, estado.Ventas.Cantidad);
                Assert.Equal(20000.00m, estado.Ventas.ObtenerPrimero().MontoTotal);
            }
            finally
            {
                LimpiarCarpeta(baseDir);
            }
        }

        [Fact]
        public void Comun_DosSedesAisladasEnCarpetasDistintas_NoMezclanInventariosPedidosNiVentas()
        {
            string baseDir = CrearCarpetaBaseTemporal();
            string dirSj = Path.Combine(baseDir, "SEDE-SJ");
            string dirAl = Path.Combine(baseDir, "SEDE-AL");
            Directory.CreateDirectory(dirSj);
            Directory.CreateDirectory(dirAl);

            try
            {
                File.WriteAllText(
                    Path.Combine(dirSj, "inventario.txt"),
                    "P001|Café SJ|500g|Bebidas|4000.00|100|0\n",
                    Encoding.UTF8);

                File.WriteAllText(
                    Path.Combine(dirAl, "inventario.txt"),
                    "P002|Arroz AL|1kg|Granos|1500.00|60|0\n",
                    Encoding.UTF8);

                var adaptador = new PersistenciaLocalSedeAdapter();
                EstadoSedeReconstruido estadoSj = adaptador.CargarYReconstruirSede(dirSj, "SEDE-SJ");
                EstadoSedeReconstruido estadoAl = adaptador.CargarYReconstruirSede(dirAl, "SEDE-AL");

                Assert.True(estadoSj.InventarioLocal.TryObtenerItem("P001", out _));
                Assert.False(estadoSj.InventarioLocal.TryObtenerItem("P002", out _));

                Assert.True(estadoAl.InventarioLocal.TryObtenerItem("P002", out _));
                Assert.False(estadoAl.InventarioLocal.TryObtenerItem("P001", out _));
            }
            finally
            {
                LimpiarCarpeta(baseDir);
            }
        }

        // =========================================================
        // 2. CASOS EXTREMOS
        // =========================================================

        [Fact]
        public void Extremo_ReconstruirDesdeDtoNulo_LanzaArgumentNullException()
        {
            var adaptador = new PersistenciaLocalSedeAdapter();

            Assert.Throws<ArgumentNullException>(() => adaptador.ReconstruirDesdeDto(null));
        }

        [Fact]
        public void Extremo_ArchivoTxtConFormatoInvalidoEnAdaptador_PropagaFormatException()
        {
            string baseDir = CrearCarpetaBaseTemporal();
            string sedeDir = Path.Combine(baseDir, "SEDE-SJ");
            Directory.CreateDirectory(sedeDir);

            try
            {
                File.WriteAllText(
                    Path.Combine(sedeDir, "inventario.txt"),
                    "P001|SoloTresCampos|10\n",
                    Encoding.UTF8);

                var adaptador = new PersistenciaLocalSedeAdapter();

                Assert.Throws<FormatException>(() => adaptador.CargarYReconstruirSede(sedeDir, "SEDE-SJ"));
            }
            finally
            {
                LimpiarCarpeta(baseDir);
            }
        }
    }
}