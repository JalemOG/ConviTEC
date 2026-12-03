using System;
using Core;
using DataStructures;
using Xunit;

namespace Core.Tests
{
    public class RendimientoPedidosEntregadosTests
    {
        private static Producto CrearProducto(
            string codigo = "P001",
            string nombre = "Café Tarrazú",
            decimal precio = 5000m) =>
            new(codigo, nombre, $"Descripción {nombre}", "Bebidas", precio);

        private static Pedido CrearPedido(
            string id,
            string destino,
            EstadoPedido estado,
            int? minutosTraslado,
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
            if (estado == EstadoPedido.Entregado && minutosTraslado.HasValue)
            {
                pedido.RegistrarEntrega(minutosTraslado.Value);
            }
            else if (estado != EstadoPedido.Pendiente)
            {
                pedido.CambiarEstado(estado);
            }

            return pedido;
        }

        // =========================================================
        // 1. CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_CalcularRendimientoPedido_DivideMontoTotalEntreMinutosTraslado()
        {
            // Arrange
            var servicio = new EstadisticasSedeService("SEDE-SJ");
            var cafe = CrearProducto("P001", "Café Tarrazú", 6000m);
            var galletas = CrearProducto("P002", "Galletas Soda", 1500m);

            // MontoTotal = (2 * 6000) + (4 * 1500) = 12,000 + 6,000 = 18,000
            // MinutosTraslado = 30 -> Rendimiento = 18,000 / 30 = 600 ₡/min
            Pedido pedido = CrearPedido(
                "PED-101",
                "Cartago",
                EstadoPedido.Entregado,
                30,
                (cafe, 2, 6000m),
                (galletas, 4, 1500m));

            // Act
            ResultadoRendimientoPedido resultado = servicio.CalcularRendimientoPedido(pedido);

            // Assert
            Assert.Equal("PED-101", resultado.IdPedido);
            Assert.Equal("Cartago", resultado.DestinoEntrega);
            Assert.Equal(18000m, resultado.MontoTotalVenta);
            Assert.Equal(30, resultado.MinutosTraslado);
            Assert.Equal(600m, resultado.Rendimiento);
        }

        [Fact]
        public void Comun_CalcularRendimientoPedidosEntregados_FiltraSoloEntregadosYCalculaCadaUno()
        {
            // Arrange
            var servicio = new EstadisticasSedeService("SEDE-SJ");
            var cafe = CrearProducto("P001", "Café Tarrazú", 4000m);
            var leche = CrearProducto("P002", "Leche Entera", 2000m);

            // PED-1: Entregado, monto 10,000, 20 min -> 500
            // PED-2: Pendiente -> debe ignorarse
            // PED-3: Entregado, monto 6,000, 15 min -> 400
            // PED-4: Cancelado -> debe ignorarse
            var pedidos = new ListaEnlazada<Pedido>();
            pedidos.AgregarAlFinal(CrearPedido(
                "PED-1", "Heredia", EstadoPedido.Entregado, 20, (cafe, 2, 4000m), (leche, 1, 2000m)));
            pedidos.AgregarAlFinal(CrearPedido(
                "PED-2", "Alajuela", EstadoPedido.Pendiente, null, (cafe, 5, 4000m)));
            pedidos.AgregarAlFinal(CrearPedido(
                "PED-3", "Cartago", EstadoPedido.Entregado, 15, (leche, 3, 2000m)));
            pedidos.AgregarAlFinal(CrearPedido(
                "PED-4", "Limón", EstadoPedido.Cancelado, null, (cafe, 4, 4000m)));

            // Act
            ResultadoRendimientoPedido[] resultados = servicio.CalcularRendimientoPedidosEntregados(pedidos);

            // Assert
            Assert.Equal(2, resultados.Length);

            Assert.Equal("PED-1", resultados[0].IdPedido);
            Assert.Equal(10000m, resultados[0].MontoTotalVenta);
            Assert.Equal(20, resultados[0].MinutosTraslado);
            Assert.Equal(500m, resultados[0].Rendimiento);

            Assert.Equal("PED-3", resultados[1].IdPedido);
            Assert.Equal(6000m, resultados[1].MontoTotalVenta);
            Assert.Equal(15, resultados[1].MinutosTraslado);
            Assert.Equal(400m, resultados[1].Rendimiento);
        }

        // =========================================================
        // 2. CASOS EXTREMOS
        // =========================================================

        [Fact]
        public void Extremo_MinutosTrasladoCero_RetornaRendimientoCeroSinDivisionPorCero()
        {
            // Arrange
            var servicio = new EstadisticasSedeService("SEDE-SJ");
            var cafe = CrearProducto("P001", "Café Tarrazú", 7500m);

            Pedido pedido = CrearPedido(
                "PED-ZERO",
                "San José",
                EstadoPedido.Entregado,
                0,
                (cafe, 2, 7500m));

            // Act
            ResultadoRendimientoPedido resultado = servicio.CalcularRendimientoPedido(pedido);

            // Assert
            Assert.Equal(15000m, resultado.MontoTotalVenta);
            Assert.Equal(0, resultado.MinutosTraslado);
            Assert.Equal(0m, resultado.Rendimiento);
        }

        [Fact]
        public void Extremo_DivisionConDecimales_ConservaPrecisionDecimal()
        {
            // Arrange
            var servicio = new EstadisticasSedeService("SEDE-SJ");
            var producto = CrearProducto("P001", "Arroz", 1000m);

            // MontoTotal = 1,000; Minutos = 40 -> 25.00
            // MontoTotal = 2,500; Minutos = 20 -> 125.00
            Pedido pedido = CrearPedido(
                "PED-DEC",
                "Paraíso",
                EstadoPedido.Entregado,
                20,
                (producto, 2, 1250m));

            // Act
            ResultadoRendimientoPedido resultado = servicio.CalcularRendimientoPedido(pedido);

            // Assert
            Assert.Equal(2500m, resultado.MontoTotalVenta);
            Assert.Equal(20, resultado.MinutosTraslado);
            Assert.Equal(125m, resultado.Rendimiento);
        }

        [Fact]
        public void Extremo_SinPedidosONingunoEntregado_RetornaArregloVacio()
        {
            // Arrange
            var servicio = new EstadisticasSedeService("SEDE-SJ");
            var cafe = CrearProducto("P001", "Café Tarrazú", 4000m);

            Pedido[] soloPendientes =
            {
                CrearPedido("PED-1", "Cartago", EstadoPedido.Pendiente, null, (cafe, 1, 4000m)),
                CrearPedido("PED-2", "Heredia", EstadoPedido.EnRuta, null, (cafe, 2, 4000m))
            };

            // Act
            ResultadoRendimientoPedido[] desdeVacio =
                servicio.CalcularRendimientoPedidosEntregados(Array.Empty<Pedido>());
            ResultadoRendimientoPedido[] desdeNulo =
                servicio.CalcularRendimientoPedidosEntregados((Pedido[]?)null);
            ResultadoRendimientoPedido[] desdeSinEntregados =
                servicio.CalcularRendimientoPedidosEntregados(soloPendientes);

            // Assert
            Assert.Empty(desdeVacio);
            Assert.Empty(desdeNulo);
            Assert.Empty(desdeSinEntregados);
        }

        [Fact]
        public void Extremo_PedidoNoEntregadoOSinMinutosTraslado_LanzaInvalidOperationException()
        {
            // Arrange
            var servicio = new EstadisticasSedeService("SEDE-SJ");
            var cafe = CrearProducto("P001", "Café Tarrazú", 4000m);

            Pedido pedidoPendiente = CrearPedido(
                "PED-PEND", "Cartago", EstadoPedido.Pendiente, null, (cafe, 1, 4000m));

            Pedido pedidoEntregadoSinMinutos = CrearPedido(
                "PED-SIN-MIN", "Cartago", EstadoPedido.Entregado, null, (cafe, 1, 4000m));
            pedidoEntregadoSinMinutos.CambiarEstado(EstadoPedido.Entregado);

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() =>
                servicio.CalcularRendimientoPedido(pedidoPendiente));

            Assert.Throws<InvalidOperationException>(() =>
                servicio.CalcularRendimientoPedido(pedidoEntregadoSinMinutos));
        }

        [Fact]
        public void Extremo_PedidoNuloOListaNula_LanzanArgumentNullException()
        {
            // Arrange
            var servicio = new EstadisticasSedeService("SEDE-SJ");
            ListaEnlazada<Pedido>? listaNula = null;

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() =>
                servicio.CalcularRendimientoPedido(null!));

            Assert.Throws<ArgumentNullException>(() =>
                servicio.CalcularRendimientoPedidosEntregados(listaNula!));
        }
    }
}