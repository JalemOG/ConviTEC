using System;
using Core;
using Xunit;

namespace Core.Tests
{
    public class ItemInventarioSedeTests
    {
        private static Producto CrearProductoBase(string codigo = "P001") =>
            new(codigo, "Refresco", "Lata 355ml", "Bebidas", 900m);

        // =========================================================
        // 1. CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_ConstructorValido_InicializaStockYReservaEnCero()
        {
            var producto = CrearProductoBase();

            var item = new ItemInventarioSede("  SEDE-SJ ", producto, 20);

            Assert.Equal("SEDE-SJ", item.CodigoSede);
            Assert.Same(producto, item.Producto);
            Assert.Equal(20, item.CantidadDisponible);
            Assert.Equal(0, item.CantidadReservada);
        }

        [Fact]
        public void Comun_AgregarStock_IncrementaCantidadDisponible()
        {
            var item = new ItemInventarioSede("SEDE-AL", CrearProductoBase(), 10);

            item.AgregarStock(15);

            Assert.Equal(25, item.CantidadDisponible);
            Assert.Equal(0, item.CantidadReservada);
        }

        [Fact]
        public void Comun_ReservarYConfirmarReserva_ActualizaReservaYDescuentaDisponible()
        {
            var item = new ItemInventarioSede("SEDE-SJ", CrearProductoBase(), 20);

            bool reservado = item.Reservar(6);
            item.ConfirmarReserva(6);

            Assert.True(reservado);
            Assert.Equal(14, item.CantidadDisponible);
            Assert.Equal(0, item.CantidadReservada);
        }

        [Fact]
        public void Comun_ReservarYLiberarReserva_RestauraCapacidadSinAlterarDisponible()
        {
            var item = new ItemInventarioSede("SEDE-SJ", CrearProductoBase(), 20);

            item.Reservar(8);
            item.LiberarReserva(5);

            Assert.Equal(20, item.CantidadDisponible);
            Assert.Equal(3, item.CantidadReservada);
        }

        [Fact]
        public void Comun_DescontarDirecto_ReduceCantidadDisponible()
        {
            var item = new ItemInventarioSede("SEDE-LI", CrearProductoBase(), 12);

            bool descontado = item.DescontarDirecto(4);

            Assert.True(descontado);
            Assert.Equal(8, item.CantidadDisponible);
        }

        // =========================================================
        // 2. CASOS EXTREMOS
        // =========================================================

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Extremo_CodigoSedeInvalido_LanzaArgumentException(string? codigoSede)
        {
            Assert.Throws<ArgumentException>(() =>
                new ItemInventarioSede(codigoSede!, CrearProductoBase(), 5));
        }

        [Fact]
        public void Extremo_ProductoNulo_LanzaArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new ItemInventarioSede("SEDE-SJ", null!, 5));
        }

        [Fact]
        public void Extremo_CantidadInicialNegativa_LanzaArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new ItemInventarioSede("SEDE-SJ", CrearProductoBase(), -1));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public void Extremo_CantidadesCeroONegativasEnOperaciones_LanzanArgumentOutOfRangeException(int cantidadInvalida)
        {
            var item = new ItemInventarioSede("SEDE-SJ", CrearProductoBase(), 10);
            item.Reservar(3);

            Assert.Throws<ArgumentOutOfRangeException>(() => item.AgregarStock(cantidadInvalida));
            Assert.Throws<ArgumentOutOfRangeException>(() => item.Reservar(cantidadInvalida));
            Assert.Throws<ArgumentOutOfRangeException>(() => item.LiberarReserva(cantidadInvalida));
            Assert.Throws<ArgumentOutOfRangeException>(() => item.ConfirmarReserva(cantidadInvalida));
            Assert.Throws<ArgumentOutOfRangeException>(() => item.DescontarDirecto(cantidadInvalida));
        }

        [Fact]
        public void Extremo_ReservarYDescontarRespetanStockYaReservado()
        {
            // Disponible: 10. Se reservan 7 -> quedan 3 libres reales.
            var item = new ItemInventarioSede("SEDE-SJ", CrearProductoBase(), 10);
            Assert.True(item.Reservar(7));

            // Intentar reservar o descontar más de las 3 unidades libres debe fallar
            Assert.False(item.Reservar(4));
            Assert.False(item.DescontarDirecto(4));

            // Tomar exactamente las 3 restantes sí debe proceder
            Assert.True(item.DescontarDirecto(3));
            Assert.Equal(7, item.CantidadDisponible);
            Assert.Equal(7, item.CantidadReservada);
        }

        [Fact]
        public void Extremo_LiberarOConfirmarMasDeLoReservado_LanzaInvalidOperationException()
        {
            var item = new ItemInventarioSede("SEDE-SJ", CrearProductoBase(), 10);
            item.Reservar(2);

            Assert.Throws<InvalidOperationException>(() => item.LiberarReserva(3));
            Assert.Throws<InvalidOperationException>(() => item.ConfirmarReserva(3));
            Assert.Equal(10, item.CantidadDisponible);
            Assert.Equal(2, item.CantidadReservada);
        }
    }
}