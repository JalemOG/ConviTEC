using System;
using Core;
using Xunit;

namespace Core.Tests
{
    public class ProductoTests
    {
        // =========================================================
        // 1. CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_ConstructorConDatosValidos_InicializaYNormalizaPropiedades()
        {
            // Act
            var producto = new Producto(
                "  P001 ",
                " Café Molido ",
                " Bolsa 500g tueste medio ",
                " Bebidas ",
                3500.50m);

            // Assert
            Assert.Equal("P001", producto.Codigo);
            Assert.Equal("Café Molido", producto.Nombre);
            Assert.Equal("Bolsa 500g tueste medio", producto.Descripcion);
            Assert.Equal("Bebidas", producto.Categoria);
            Assert.Equal(3500.50m, producto.Precio);
        }

        [Fact]
        public void Comun_ActualizarPrecioConValorValido_ActualizaElPrecio()
        {
            // Arrange
            var producto = new Producto("P002", "Agua Mineral", "Botella 600ml", "Bebidas", 800m);

            // Act
            producto.ActualizarPrecio(950m);

            // Assert
            Assert.Equal(950m, producto.Precio);
        }

        // =========================================================
        // 2. CASOS EXTREMOS
        // =========================================================

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Extremo_CodigoNuloVacioOEspacios_LanzaArgumentException(string? codigoInvalido)
        {
            Assert.Throws<ArgumentException>(() =>
                new Producto(codigoInvalido!, "Galletas", "Empaque 120g", "Snacks", 1200m));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Extremo_NombreNuloVacioOEspacios_LanzaArgumentException(string? nombreInvalido)
        {
            Assert.Throws<ArgumentException>(() =>
                new Producto("P003", nombreInvalido!, "Empaque 120g", "Snacks", 1200m));
        }

        [Fact]
        public void Extremo_DescripcionYCategoriaNulas_AsignanCadenaVaciaSinError()
        {
            var producto = new Producto("P004", "Pan Casero", null!, null!, 1500m);

            Assert.Equal(string.Empty, producto.Descripcion);
            Assert.Equal(string.Empty, producto.Categoria);
        }

        [Fact]
        public void Extremo_PrecioCero_EsPermitido()
        {
            var producto = new Producto("P005", "Muestra Promocional", "Cortesía", "Promo", 0m);

            Assert.Equal(0m, producto.Precio);
        }

        [Theory]
        [InlineData(-0.01)]
        [InlineData(-1500)]
        public void Extremo_PrecioNegativoEnConstructor_LanzaArgumentOutOfRangeException(decimal precioNegativo)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new Producto("P006", "Jugo Natural", "Envase 350ml", "Bebidas", precioNegativo));
        }

        [Fact]
        public void Extremo_ActualizarPrecioNegativo_LanzaArgumentOutOfRangeExceptionYConservaAnterior()
        {
            var producto = new Producto("P007", "Chocolate", "Barra 80g", "Dulces", 1100m);

            Assert.Throws<ArgumentOutOfRangeException>(() => producto.ActualizarPrecio(-10m));
            Assert.Equal(1100m, producto.Precio);
        }
    }
}