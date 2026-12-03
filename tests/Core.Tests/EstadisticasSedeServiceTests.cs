using System;
using Core;
using DataStructures;
using Xunit;

namespace Core.Tests
{
    public class EstadisticasSedeServiceTests
    {
        private static Producto CrearProducto(
            string codigo,
            string nombre,
            string categoria,
            decimal precio) =>
            new(codigo, nombre, $"Descripción {nombre}", categoria, precio);

        private static Pedido CrearPedido(
            string id,
            string destino,
            EstadoPedido estado,
            params (Producto producto, int cantidad, decimal precioUnitario)[] lineas)
        {
            var items = new ItemPedido[lineas.Length];
            for (int i = 0; i < lineas.Length; i++)
            {
                items[i] = new ItemPedido(
                    lineas[i].producto,
                    lineas[i].cantidad,
                    lineas[i].precioUnitario);
            }

            var pedido = new Pedido(id, "SEDE-SJ", destino, items);
            if (estado != EstadoPedido.Pendiente)
            {
                pedido.CambiarEstado(estado);
            }

            return pedido;
        }

        // =========================================================
        // 1. CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_MultiplesPedidosEntregados_SeleccionaProductoConMayorIngresoHistorico()
        {
            // Arrange
            var servicio = new EstadisticasSedeService("SEDE-SJ");

            var cafe = CrearProducto("P001", "Café Tarrazú", "Bebidas", 4000m);
            var galletas = CrearProducto("P002", "Galletas Soda", "Snacks", 900m);
            var leche = CrearProducto("P003", "Leche Entera", "Lácteos", 1200m);

            // Café: 3 * 4000 = 12,000
            // Galletas: (10 * 900) + (8 * 900) = 9,000 + 7,200 = 16,200  <-- Producto Estrella
            // Leche: 5 * 1200 = 6,000
            var pedidos = new ListaEnlazada<Pedido>();
            pedidos.AgregarAlFinal(CrearPedido(
                "PED-1",
                "Cartago",
                EstadoPedido.Entregado,
                (cafe, 3, 4000m),
                (galletas, 10, 900m)));
            pedidos.AgregarAlFinal(CrearPedido(
                "PED-2",
                "Heredia",
                EstadoPedido.Entregado,
                (galletas, 8, 900m),
                (leche, 5, 1200m)));

            // Act
            ResultadoProductoEstrella resultado = servicio.ObtenerProductoEstrella(pedidos);

            // Assert
            Assert.True(resultado.HayProductoEstrella);
            Assert.Equal("P002", resultado.CodigoProducto);
            Assert.Equal("Galletas Soda", resultado.NombreProducto);
            Assert.Equal("Snacks", resultado.Categoria);
            Assert.Equal(18, resultado.UnidadesVendidasTotales);
            Assert.Equal(16200m, resultado.IngresoTotalGenerado);
            Assert.Equal(string.Empty, resultado.MotivoSinResultado);
        }

        [Fact]
        public void Comun_IgnoraPedidosNoEntregados_SoloConsideraEstadoEntregado()
        {
            // Arrange
            var servicio = new EstadisticasSedeService("SEDE-SJ");

            var cafe = CrearProducto("P001", "Café Tarrazú", "Bebidas", 4000m);
            var arroz = CrearProducto("P002", "Arroz", "Granos", 1500m);

            // Arroz tiene 50 * 1500 = 75,000 pero está Pendiente o Cancelado
            // Café tiene 2 * 4000 = 8,000 y está Entregado
            var pedidos = new[]
            {
                CrearPedido("PED-1", "Cartago", EstadoPedido.Pendiente, (arroz, 30, 1500m)),
                CrearPedido("PED-2", "Alajuela", EstadoPedido.Cancelado, (arroz, 20, 1500m)),
                CrearPedido("PED-3", "Heredia", EstadoPedido.EnRuta, (arroz, 10, 1500m)),
                CrearPedido("PED-4", "Paraíso", EstadoPedido.Entregado, (cafe, 2, 4000m))
            };

            // Act
            ResultadoProductoEstrella resultado = servicio.ObtenerProductoEstrella(pedidos);

            // Assert
            Assert.True(resultado.HayProductoEstrella);
            Assert.Equal("P001", resultado.CodigoProducto);
            Assert.Equal(2, resultado.UnidadesVendidasTotales);
            Assert.Equal(8000m, resultado.IngresoTotalGenerado);
        }

        // =========================================================
        // 2. CASOS EXTREMOS
        // =========================================================

        [Fact]
        public void Extremo_SinPedidosONingunoEntregado_RetornaSinProductoEstrella()
        {
            // Arrange
            var servicio = new EstadisticasSedeService("SEDE-SJ");
            var cafe = CrearProducto("P001", "Café Tarrazú", "Bebidas", 4000m);

            var soloPendientes = new[]
            {
                CrearPedido("PED-1", "Cartago", EstadoPedido.Pendiente, (cafe, 5, 4000m)),
                CrearPedido("PED-2", "Heredia", EstadoPedido.Cancelado, (cafe, 3, 4000m))
            };

            // Act
            ResultadoProductoEstrella sinPedidos = servicio.ObtenerProductoEstrella(Array.Empty<Pedido>());
            ResultadoProductoEstrella sinEntregados = servicio.ObtenerProductoEstrella(soloPendientes);

            // Assert
            Assert.False(sinPedidos.HayProductoEstrella);
            Assert.Equal(0, sinPedidos.UnidadesVendidasTotales);
            Assert.Equal(0m, sinPedidos.IngresoTotalGenerado);
            Assert.NotEmpty(sinPedidos.MotivoSinResultado);

            Assert.False(sinEntregados.HayProductoEstrella);
            Assert.Equal(0, sinEntregados.UnidadesVendidasTotales);
            Assert.Equal(0m, sinEntregados.IngresoTotalGenerado);
            Assert.NotEmpty(sinEntregados.MotivoSinResultado);
        }

        [Fact]
        public void Extremo_EmpateEnIngresoTotal_DesempataPorMayorCantidadDeUnidades()
        {
            // Arrange
            var servicio = new EstadisticasSedeService("SEDE-SJ");

            // Producto A: 10 unidades * 1,000 = 10,000
            // Producto B: 5 unidades * 2,000 = 10,000
            var prodA = CrearProducto("P001", "Producto A", "CatA", 1000m);
            var prodB = CrearProducto("P002", "Producto B", "CatB", 2000m);

            var pedidos = new[]
            {
                CrearPedido("PED-1", "Cartago", EstadoPedido.Entregado, (prodB, 5, 2000m)),
                CrearPedido("PED-2", "Heredia", EstadoPedido.Entregado, (prodA, 10, 1000m))
            };

            // Act
            ResultadoProductoEstrella resultado = servicio.ObtenerProductoEstrella(pedidos);

            // Assert
            Assert.True(resultado.HayProductoEstrella);
            Assert.Equal("P001", resultado.CodigoProducto);
            Assert.Equal(10, resultado.UnidadesVendidasTotales);
            Assert.Equal(10000m, resultado.IngresoTotalGenerado);
        }

        [Fact]
        public void Extremo_PrecioUnitarioCambiaEntreVentas_UsaPrecioRegistradoEnCadaVenta()
        {
            // Arrange
            var servicio = new EstadisticasSedeService("SEDE-SJ");

            // Precio actual en catálogo es 5,000, pero las ventas entregadas ocurrieron a 2,000 y 3,000
            var cafe = CrearProducto("P001", "Café Reserva", "Bebidas", 5000m);

            var pedidos = new[]
            {
                CrearPedido("PED-1", "Cartago", EstadoPedido.Entregado, (cafe, 2, 2000m)), // 4,000
                CrearPedido("PED-2", "Heredia", EstadoPedido.Entregado, (cafe, 3, 3000m))  // 9,000
            };

            // Act
            ResultadoProductoEstrella resultado = servicio.ObtenerProductoEstrella(pedidos);

            // Assert
            Assert.True(resultado.HayProductoEstrella);
            Assert.Equal("P001", resultado.CodigoProducto);
            Assert.Equal(5, resultado.UnidadesVendidasTotales);
            Assert.Equal(13000m, resultado.IngresoTotalGenerado);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Extremo_CodigoSedeInvalidoEnConstructor_LanzaArgumentException(string? codigoSedeInvalido)
        {
            Assert.Throws<ArgumentException>(() => new EstadisticasSedeService(codigoSedeInvalido!));
        }

        [Fact]
        public void Extremo_ListaPedidosNula_LanzaArgumentNullException()
        {
            var servicio = new EstadisticasSedeService("SEDE-SJ");
            ListaEnlazada<Pedido>? listaNula = null;

            Assert.Throws<ArgumentNullException>(() => servicio.ObtenerProductoEstrella(listaNula!));
        }
    }
}