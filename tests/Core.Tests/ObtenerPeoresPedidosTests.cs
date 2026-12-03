using System;
using Core;
using DataStructures;
using Xunit;

namespace Core.Tests
{
    public class ObtenerPeoresPedidosTests
    {
        private static Producto CrearProducto(
            string codigo = "P001",
            string nombre = "Café Tarrazú",
            decimal precio = 5000m) =>
            new(codigo, nombre, $"Descripción {nombre}", "Bebidas", precio);

        private static Pedido CrearPedidoEntregado(
            string id,
            string destino,
            int minutosTraslado,
            decimal precioUnitario,
            int cantidad)
        {
            var producto = CrearProducto("P001", "Café Tarrazú", precioUnitario);
            var items = new[] { new ItemPedido(producto, cantidad, precioUnitario) };
            var pedido = new Pedido(id, "SEDE-SJ", destino, items);
            pedido.RegistrarEntrega(minutosTraslado);
            return pedido;
        }

        private static ResultadoRendimientoPedido CrearRendimiento(
            string id,
            string destino,
            decimal montoTotal,
            int minutosTraslado,
            decimal rendimiento) =>
            new(
                idPedido: id,
                fechaCreacion: new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc),
                destinoEntrega: destino,
                montoTotalVenta: montoTotal,
                minutosTraslado: minutosTraslado,
                rendimiento: rendimiento);

        // =========================================================
        // 1. CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_OrdenaDeMenorAMayorRendimientoSinLimite()
        {
            // Arrange
            var selector = new ObtenerPeoresPedidos();
            ResultadoRendimientoPedido[] entrada =
            {
                CrearRendimiento("PED-1", "Cartago", 15000m, 30, 500m),
                CrearRendimiento("PED-2", "Heredia", 6000m, 40, 150m),   // peor
                CrearRendimiento("PED-3", "Alajuela", 9000m, 30, 300m),
                CrearRendimiento("PED-4", "Limón", 24000m, 30, 800m)     // mejor
            };

            // Act
            ResultadoRendimientoPedido[] resultado = selector.Ejecutar(entrada);

            // Assert
            Assert.Equal(4, resultado.Length);
            Assert.Equal("PED-2", resultado[0].IdPedido);
            Assert.Equal(150m, resultado[0].Rendimiento);
            Assert.Equal("PED-3", resultado[1].IdPedido);
            Assert.Equal(300m, resultado[1].Rendimiento);
            Assert.Equal("PED-1", resultado[2].IdPedido);
            Assert.Equal(500m, resultado[2].Rendimiento);
            Assert.Equal("PED-4", resultado[3].IdPedido);
            Assert.Equal(800m, resultado[3].Rendimiento);
        }

        [Fact]
        public void Comun_ConLimite_DevuelveSoloLosNPeoresPedidos()
        {
            // Arrange
            var selector = new ObtenerPeoresPedidos();
            ResultadoRendimientoPedido[] entrada =
            {
                CrearRendimiento("PED-1", "Cartago", 12000m, 20, 600m),
                CrearRendimiento("PED-2", "Heredia", 5000m, 50, 100m),
                CrearRendimiento("PED-3", "Alajuela", 8000m, 40, 200m),
                CrearRendimiento("PED-4", "Paraíso", 10000m, 25, 400m)
            };

            // Act
            ResultadoRendimientoPedido[] peoresDos = selector.Ejecutar(entrada, limite: 2);

            // Assert
            Assert.Equal(2, peoresDos.Length);
            Assert.Equal("PED-2", peoresDos[0].IdPedido);
            Assert.Equal(100m, peoresDos[0].Rendimiento);
            Assert.Equal("PED-3", peoresDos[1].IdPedido);
            Assert.Equal(200m, peoresDos[1].Rendimiento);
        }

        [Fact]
        public void Comun_EstadisticasSedeService_FiltraEntregadosYDevuelvePeoresPedidos()
        {
            // Arrange
            var servicio = new EstadisticasSedeService("SEDE-SJ");
            var pedidos = new ListaEnlazada<Pedido>();

            // PED-1: 10,000 / 20 = 500
            pedidos.AgregarAlFinal(CrearPedidoEntregado("PED-1", "Cartago", 20, 5000m, 2));
            // PED-2: 6,000 / 60 = 100 (peor)
            pedidos.AgregarAlFinal(CrearPedidoEntregado("PED-2", "Heredia", 60, 6000m, 1));
            // PED-3: 9,000 / 30 = 300
            pedidos.AgregarAlFinal(CrearPedidoEntregado("PED-3", "Alajuela", 30, 3000m, 3));
            // PED-4: Pendiente -> debe ignorarse
            var pendiente = new Pedido("PED-4", "SEDE-SJ", "Limón",
                new[] { new ItemPedido(CrearProducto(), 1, 1000m) });
            pedidos.AgregarAlFinal(pendiente);

            // Act
            ResultadoRendimientoPedido[] peores = servicio.ObtenerPeoresPedidos(pedidos);

            // Assert
            Assert.Equal(3, peores.Length);
            Assert.Equal("PED-2", peores[0].IdPedido);
            Assert.Equal(100m, peores[0].Rendimiento);
            Assert.Equal("PED-3", peores[1].IdPedido);
            Assert.Equal(300m, peores[1].Rendimiento);
            Assert.Equal("PED-1", peores[2].IdPedido);
            Assert.Equal(500m, peores[2].Rendimiento);
        }

        // =========================================================
        // 2. CASOS EXTREMOS
        // =========================================================

        [Fact]
        public void Extremo_EmpateEnRendimiento_ConservaOrdenOriginalEstable()
        {
            // Arrange
            var selector = new ObtenerPeoresPedidos();
            ResultadoRendimientoPedido[] entrada =
            {
                CrearRendimiento("PED-EMP-1", "Cartago", 4000m, 20, 200m),
                CrearRendimiento("PED-RAPIDO", "Heredia", 15000m, 15, 1000m),
                CrearRendimiento("PED-EMP-2", "Alajuela", 8000m, 40, 200m)
            };

            // Act
            ResultadoRendimientoPedido[] resultado = selector.Ejecutar(entrada);

            // Assert
            Assert.Equal(3, resultado.Length);
            Assert.Equal("PED-EMP-1", resultado[0].IdPedido);
            Assert.Equal("PED-EMP-2", resultado[1].IdPedido);
            Assert.Equal("PED-RAPIDO", resultado[2].IdPedido);
        }

        [Fact]
        public void Extremo_NoMutaElArregloOriginalDeEntrada()
        {
            // Arrange
            var selector = new ObtenerPeoresPedidos();
            ResultadoRendimientoPedido[] original =
            {
                CrearRendimiento("PED-1", "Cartago", 10000m, 20, 500m),
                CrearRendimiento("PED-2", "Heredia", 4000m, 40, 100m)
            };

            // Act
            ResultadoRendimientoPedido[] ordenado = selector.Ejecutar(original);

            // Assert
            Assert.Equal("PED-1", original[0].IdPedido);
            Assert.Equal(500m, original[0].Rendimiento);
            Assert.Equal("PED-2", ordenado[0].IdPedido);
            Assert.Equal(100m, ordenado[0].Rendimiento);
        }

        [Fact]
        public void Extremo_ArregloNuloVacioOUnElemento_ManejaSinError()
        {
            // Arrange
            var selector = new ObtenerPeoresPedidos();
            var unico = new[] { CrearRendimiento("PED-UNICO", "Cartago", 5000m, 25, 200m) };

            // Act
            ResultadoRendimientoPedido[] desdeNulo = selector.Ejecutar(null);
            ResultadoRendimientoPedido[] desdeVacio = selector.Ejecutar(Array.Empty<ResultadoRendimientoPedido>());
            ResultadoRendimientoPedido[] desdeUno = selector.Ejecutar(unico);
            ResultadoRendimientoPedido[] limiteMayorQueCantidad = selector.Ejecutar(unico, limite: 5);

            // Assert
            Assert.Empty(desdeNulo);
            Assert.Empty(desdeVacio);
            Assert.Single(desdeUno);
            Assert.Equal("PED-UNICO", desdeUno[0].IdPedido);
            Assert.Single(limiteMayorQueCantidad);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-10)]
        public void Extremo_LimiteCeroONegativo_LanzaArgumentOutOfRangeException(int limiteInvalido)
        {
            var selector = new ObtenerPeoresPedidos();
            var entrada = new[] { CrearRendimiento("PED-1", "Cartago", 5000m, 25, 200m) };

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                selector.Ejecutar(entrada, limite: limiteInvalido));
        }

        [Fact]
        public void Extremo_ElementoNuloDentroDelArreglo_LanzaArgumentNullException()
        {
            var selector = new ObtenerPeoresPedidos();
            var entradaConNulo = new ResultadoRendimientoPedido?[]
            {
                CrearRendimiento("PED-1", "Cartago", 5000m, 25, 200m),
                null
            };

            Assert.Throws<ArgumentNullException>(() =>
                selector.Ejecutar(entradaConNulo!));
        }
    }
}