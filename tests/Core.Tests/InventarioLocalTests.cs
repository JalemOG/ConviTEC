using System;
using Core;
using Xunit;

namespace Core.Tests
{
    public class InventarioLocalTests
    {
        private static Producto CrearProducto(
            string codigo,
            string nombre,
            string categoria,
            decimal precio) =>
            new(codigo, nombre, $"Descripción {nombre}", categoria, precio);

        private static ItemInventarioSede CrearItem(
            string sede,
            string codigo,
            string nombre,
            string categoria,
            decimal precio,
            int cantidadInicial,
            int reservar = 0)
        {
            var item = new ItemInventarioSede(
                sede,
                CrearProducto(codigo, nombre, categoria, precio),
                cantidadInicial);

            if (reservar > 0)
            {
                item.Reservar(reservar);
            }

            return item;
        }

        // =========================================================
        // 1. CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_ObtenerListadoInventario_RetornaProductosOrdenadosConPrecioYDisponibilidad()
        {
            var inventario = new InventarioLocal("SEDE-SJ");
            inventario.EstablecerItem(CrearItem("SEDE-SJ", "P010", "Arroz", "Granos", 1450m, 30));
            inventario.EstablecerItem(CrearItem("SEDE-SJ", "P002", "Café Molido", "Bebidas", 3600m, 15, reservar: 3));
            inventario.EstablecerItem(CrearItem("SEDE-SJ", "P025", "Azúcar", "Abarrotes", 1100m, 40));
            inventario.EstablecerItem(CrearItem("SEDE-SJ", "P007", "Leche", "Lácteos", 950m, 12));

            ResumenInventarioLocal[] listado = inventario.ObtenerListadoInventario();

            Assert.Equal(4, listado.Length);

            Assert.Equal("P002", listado[0].CodigoProducto);
            Assert.Equal("Café Molido", listado[0].NombreProducto);
            Assert.Equal("Bebidas", listado[0].Categoria);
            Assert.Equal(3600m, listado[0].Precio);
            Assert.Equal(15, listado[0].UnidadesDisponibles);
            Assert.Equal(3, listado[0].UnidadesReservadas);

            Assert.Equal("P007", listado[1].CodigoProducto);
            Assert.Equal("Leche", listado[1].NombreProducto);
            Assert.Equal(950m, listado[1].Precio);
            Assert.Equal(12, listado[1].UnidadesDisponibles);

            Assert.Equal("P010", listado[2].CodigoProducto);
            Assert.Equal("Arroz", listado[2].NombreProducto);
            Assert.Equal(1450m, listado[2].Precio);
            Assert.Equal(30, listado[2].UnidadesDisponibles);

            Assert.Equal("P025", listado[3].CodigoProducto);
            Assert.Equal("Azúcar", listado[3].NombreProducto);
            Assert.Equal(1100m, listado[3].Precio);
            Assert.Equal(40, listado[3].UnidadesDisponibles);
        }

        [Fact]
        public void Comun_ConstructorSedeValida_NormalizaCodigoSede()
        {
            var inventario = new InventarioLocal("  SEDE-LIM  ");

            Assert.Equal("SEDE-LIM", inventario.CodigoSede);
            Assert.Empty(inventario.ObtenerListadoInventario());
        }

        // =========================================================
        // 2. CASOS EXTREMOS
        // =========================================================

        [Fact]
        public void Extremo_InventarioVacio_RetornaArregloVacioSinExcepciones()
        {
            var inventario = new InventarioLocal("SEDE-AL");

            ResumenInventarioLocal[] listado = inventario.ObtenerListadoInventario();

            Assert.NotNull(listado);
            Assert.Empty(listado);
        }

        [Fact]
        public void Extremo_UnSoloProductoConStockCero_ListaUnElementoConCeroUnidades()
        {
            var inventario = new InventarioLocal("SEDE-LIB");
            inventario.EstablecerItem(CrearItem("SEDE-LIB", "P001", "Agua", "Bebidas", 750m, 0));

            ResumenInventarioLocal[] listado = inventario.ObtenerListadoInventario();

            Assert.Single(listado);
            Assert.Equal("P001", listado[0].CodigoProducto);
            Assert.Equal(750m, listado[0].Precio);
            Assert.Equal(0, listado[0].UnidadesDisponibles);
        }

        [Fact]
        public void Extremo_ReinsertarMismoCodigoConEspacios_ActualizaSinDuplicarFilas()
        {
            var inventario = new InventarioLocal("SEDE-SJ");
            inventario.EstablecerItem(CrearItem("SEDE-SJ", "P005", "Pan", "Panadería", 1200m, 10));
            inventario.EstablecerItem(CrearItem("SEDE-SJ", "  P005  ", "Pan Integral", "Panadería", 1350m, 25));

            ResumenInventarioLocal[] listado = inventario.ObtenerListadoInventario();

            Assert.Single(listado);
            Assert.Equal("P005", listado[0].CodigoProducto);
            Assert.Equal("Pan Integral", listado[0].NombreProducto);
            Assert.Equal(1350m, listado[0].Precio);
            Assert.Equal(25, listado[0].UnidadesDisponibles);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Extremo_CodigoSedeInvalido_LanzaArgumentException(string? codigoSede)
        {
            Assert.Throws<ArgumentException>(() => new InventarioLocal(codigoSede!));
        }

        [Fact]
        public void Extremo_EstablecerItemNulo_LanzaArgumentNullException()
        {
            var inventario = new InventarioLocal("SEDE-SJ");

            Assert.Throws<ArgumentNullException>(() => inventario.EstablecerItem(null!));
        }
    }
}