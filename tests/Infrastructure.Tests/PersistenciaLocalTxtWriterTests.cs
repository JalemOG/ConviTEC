using System;
using System.IO;
using System.Text;
using Infrastructure;
using Xunit;

namespace Infrastructure.Tests
{
    public class PersistenciaLocalTxtWriterTests
    {
        private static string CrearDirectorioTemporal()
        {
            string dir = Path.Combine(Path.GetTempPath(), "convitec_writer_txt_" + Guid.NewGuid().ToString("N"));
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
        public void Comun_GuardarYLeerConLoader_PreservaInventarioPedidosYVentas()
        {
            string dir = CrearDirectorioTemporal();
            try
            {
                var fechaPedido = new DateTime(2026, 12, 2, 10, 30, 0, DateTimeKind.Utc);
                var fechaVenta = new DateTime(2026, 12, 2, 11, 0, 0, DateTimeKind.Utc);

                var datosEntrada = new DatosSedeLocalDto
                {
                    CodigoSede = "SEDE-SJ",
                    Inventario = new[]
                    {
                        new ItemInventarioLocalDto
                        {
                            CodigoProducto = "P001",
                            Nombre = "Café Tarrazú",
                            Descripcion = "Grano molido 500g",
                            Categoria = "Bebidas",
                            Precio = 4000.50m,
                            CantidadDisponible = 45,
                            CantidadReservada = 5
                        }
                    },
                    Pedidos = new[]
                    {
                        new PedidoLocalDto
                        {
                            IdPedido = "PED-001",
                            FechaCreacion = fechaPedido,
                            CodigoSedeOrigen = "SEDE-SJ",
                            DestinoEntrega = "Cartago",
                            EstadoPedido = "Pendiente",
                            MinutosTraslado = null,
                            SedesInvolucradas = new[] { "SEDE-SJ", "SEDE-AL" },
                            Items = new[]
                            {
                                new LineaTransaccionLocalDto
                                {
                                    CodigoProducto = "P001",
                                    Nombre = "Café Tarrazú",
                                    Descripcion = "Grano molido 500g",
                                    Categoria = "Bebidas",
                                    Cantidad = 2,
                                    PrecioUnitario = 4000.50m
                                }
                            }
                        }
                    },
                    Ventas = new[]
                    {
                        new VentaLocalDto
                        {
                            IdVenta = "VTA-001",
                            IdPedido = "PED-000",
                            FechaTransaccion = fechaVenta,
                            CodigoSede = "SEDE-SJ",
                            DestinoEntrega = "Heredia",
                            MinutosTraslado = 20,
                            MontoTotal = 8001.00m,
                            Items = new[]
                            {
                                new LineaTransaccionLocalDto
                                {
                                    CodigoProducto = "P001",
                                    Nombre = "Café Tarrazú",
                                    Descripcion = "Grano molido 500g",
                                    Categoria = "Bebidas",
                                    Cantidad = 2,
                                    PrecioUnitario = 4000.50m
                                }
                            }
                        }
                    }
                };

                PersistenciaLocalTxtWriter.GuardarDatosSede(dir, datosEntrada);

                DatosSedeLocalDto recargados = PersistenciaLocalTxtLoader.CargarDatosSede(dir, "SEDE-SJ");

                Assert.Single(recargados.Inventario);
                Assert.Equal("P001", recargados.Inventario[0].CodigoProducto);
                Assert.Equal(4000.50m, recargados.Inventario[0].Precio);
                Assert.Equal(45, recargados.Inventario[0].CantidadDisponible);
                Assert.Equal(5, recargados.Inventario[0].CantidadReservada);

                Assert.Single(recargados.Pedidos);
                Assert.Equal("PED-001", recargados.Pedidos[0].IdPedido);
                Assert.Equal("Pendiente", recargados.Pedidos[0].EstadoPedido);
                Assert.Null(recargados.Pedidos[0].MinutosTraslado);
                Assert.Equal(new[] { "SEDE-SJ", "SEDE-AL" }, recargados.Pedidos[0].SedesInvolucradas);

                Assert.Single(recargados.Ventas);
                Assert.Equal("VTA-001", recargados.Ventas[0].IdVenta);
                Assert.Equal(8001.00m, recargados.Ventas[0].MontoTotal);
            }
            finally
            {
                LimpiarDirectorio(dir);
            }
        }

        [Fact]
        public void Comun_TextosConDelimitadores_SanitizaParaNoRomperElFormatoTxt()
        {
            string dir = CrearDirectorioTemporal();
            try
            {
                string rutaInv = Path.Combine(dir, PersistenciaLocalTxtLoader.NombreArchivoInventario);
                var items = new[]
                {
                    new ItemInventarioLocalDto
                    {
                        CodigoProducto = "P001",
                        Nombre = "Café | Especial",
                        Descripcion = "Línea 1\nLínea 2; sub:campo",
                        Categoria = "Bebidas",
                        Precio = 2500m,
                        CantidadDisponible = 10,
                        CantidadReservada = 0
                    }
                };

                PersistenciaLocalTxtWriter.GuardarInventario(rutaInv, items);

                ItemInventarioLocalDto[] leidos = PersistenciaLocalTxtLoader.CargarInventario(rutaInv);
                Assert.Single(leidos);
                Assert.Equal("P001", leidos[0].CodigoProducto);
                Assert.Equal(2500m, leidos[0].Precio);
                Assert.Equal(10, leidos[0].CantidadDisponible);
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
        public void Extremo_ArreglosVaciosONulos_GeneraArchivosVaciosSinError()
        {
            string dir = CrearDirectorioTemporal();
            try
            {
                string rutaInv = Path.Combine(dir, PersistenciaLocalTxtLoader.NombreArchivoInventario);
                string rutaPed = Path.Combine(dir, PersistenciaLocalTxtLoader.NombreArchivoPedidos);
                string rutaVta = Path.Combine(dir, PersistenciaLocalTxtLoader.NombreArchivoVentas);

                PersistenciaLocalTxtWriter.GuardarInventario(rutaInv, null);
                PersistenciaLocalTxtWriter.GuardarPedidos(rutaPed, Array.Empty<PedidoLocalDto>());
                PersistenciaLocalTxtWriter.GuardarVentas(rutaVta, null);

                Assert.True(File.Exists(rutaInv));
                Assert.Empty(PersistenciaLocalTxtLoader.CargarInventario(rutaInv));
                Assert.Empty(PersistenciaLocalTxtLoader.CargarPedidos(rutaPed));
                Assert.Empty(PersistenciaLocalTxtLoader.CargarVentas(rutaVta));
            }
            finally
            {
                LimpiarDirectorio(dir);
            }
        }

        [Fact]
        public void Extremo_ValoresNegativosOPedidoSinItems_LanzaExcepcion()
        {
            string dir = CrearDirectorioTemporal();
            try
            {
                string rutaInv = Path.Combine(dir, PersistenciaLocalTxtLoader.NombreArchivoInventario);
                var invNegativo = new[]
                {
                    new ItemInventarioLocalDto
                    {
                        CodigoProducto = "P001",
                        Nombre = "Café",
                        Precio = -1m,
                        CantidadDisponible = 5,
                        CantidadReservada = 0
                    }
                };
                Assert.Throws<ArgumentOutOfRangeException>(() =>
                    PersistenciaLocalTxtWriter.GuardarInventario(rutaInv, invNegativo));

                string rutaPed = Path.Combine(dir, PersistenciaLocalTxtLoader.NombreArchivoPedidos);
                var pedidoSinItems = new[]
                {
                    new PedidoLocalDto
                    {
                        IdPedido = "PED-1",
                        FechaCreacion = DateTime.UtcNow,
                        CodigoSedeOrigen = "SEDE-SJ",
                        DestinoEntrega = "Cartago",
                        EstadoPedido = "Pendiente",
                        Items = Array.Empty<LineaTransaccionLocalDto>()
                    }
                };
                Assert.Throws<ArgumentException>(() =>
                    PersistenciaLocalTxtWriter.GuardarPedidos(rutaPed, pedidoSinItems));
            }
            finally
            {
                LimpiarDirectorio(dir);
            }
        }
    }
}