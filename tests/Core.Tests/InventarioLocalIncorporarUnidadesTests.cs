using System;
using Core;
using Xunit;

namespace Core.Tests
{
    public class InventarioLocalIncorporarUnidadesTests
    {
        private static InventarioLocal CrearInventarioInicial()
        {
            var inventario = new InventarioLocal("SEDE-SJ");
            var cafe = new Producto("P001", "Café Molido", "Bolsa 500g", "Bebidas", 3500m);
            var arroz = new Producto("P002", "Arroz", "Saco 1kg", "Granos", 1400m);

            inventario.EstablecerItem(new ItemInventarioSede("SEDE-SJ", cafe, 10));
            inventario.EstablecerItem(new ItemInventarioSede("SEDE-SJ", arroz, 0));

            return inventario;
        }

        // =========================================================
        // 1. CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_IncorporarUnidadesAProductoExistente_IncrementaDisponibleYReflejaEnListado()
        {
            // Arrange
            InventarioLocal inventario = CrearInventarioInicial();

            // Act
            ResultadoIncorporacionInventario resultado = inventario.IncorporarUnidades("P001", 15);

            // Assert
            Assert.True(resultado.Exitoso);
            Assert.Equal("P001", resultado.CodigoProducto);
            Assert.Equal(15, resultado.UnidadesIncorporadas);
            Assert.Equal(25, resultado.CantidadDisponibleActual);
            Assert.Equal(string.Empty, resultado.Mensaje);

            ResumenInventarioLocal[] listado = inventario.ObtenerListadoInventario();
            Assert.Equal(25, listado[0].UnidadesDisponibles);
        }

        [Fact]
        public void Comun_IncorporarUnidadesAProductoConStockCero_ReabasteceCorrectamente()
        {
            // Arrange
            InventarioLocal inventario = CrearInventarioInicial();

            // Act
            ResultadoIncorporacionInventario resultado = inventario.IncorporarUnidades(" p002 ", 12);

            // Assert
            Assert.True(resultado.Exitoso);
            Assert.Equal("P002", resultado.CodigoProducto);
            Assert.Equal(12, resultado.CantidadDisponibleActual);
        }

        // =========================================================
        // 2. CASOS EXTREMOS
        // =========================================================

        [Fact]
        public void Extremo_ProductoInexistenteEnInventarioLocal_RetornaFallidoSinAlterarInventario()
        {
            // Arrange
            InventarioLocal inventario = CrearInventarioInicial();

            // Act
            ResultadoIncorporacionInventario resultado = inventario.IncorporarUnidades("P999", 5);

            // Assert
            Assert.False(resultado.Exitoso);
            Assert.Equal("P999", resultado.CodigoProducto);
            Assert.Equal(5, resultado.UnidadesIncorporadas);
            Assert.NotEmpty(resultado.Mensaje);

            ResumenInventarioLocal[] listado = inventario.ObtenerListadoInventario();
            Assert.Equal(2, listado.Length);
            Assert.Equal(10, listado[0].UnidadesDisponibles);
            Assert.Equal(0, listado[1].UnidadesDisponibles);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-20)]
        public void Extremo_CantidadCeroONegativa_RetornaFallidoYNoModificaStock(int cantidadInvalida)
        {
            // Arrange
            InventarioLocal inventario = CrearInventarioInicial();

            // Act
            ResultadoIncorporacionInventario resultado = inventario.IncorporarUnidades("P001", cantidadInvalida);

            // Assert
            Assert.False(resultado.Exitoso);
            Assert.Equal(cantidadInvalida, resultado.UnidadesIncorporadas);
            Assert.NotEmpty(resultado.Mensaje);

            Assert.True(inventario.TryObtenerItem("P001", out ItemInventarioSede? item));
            Assert.Equal(10, item!.CantidadDisponible);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Extremo_CodigoProductoNuloVacioOEspacios_RetornaFallido(string? codigoInvalido)
        {
            // Arrange
            InventarioLocal inventario = CrearInventarioInicial();

            // Act
            ResultadoIncorporacionInventario resultado = inventario.IncorporarUnidades(codigoInvalido!, 5);

            // Assert
            Assert.False(resultado.Exitoso);
            Assert.NotEmpty(resultado.Mensaje);
        }
    }
}