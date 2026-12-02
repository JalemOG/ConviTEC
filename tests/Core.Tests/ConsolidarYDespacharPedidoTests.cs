using System;
using Core;
using Xunit;

namespace Core.Tests
{
    public class ConsolidarYDespacharPedidoTests
    {
        private static InventarioLocal CrearInventarioConReservas()
        {
            var inventario = new InventarioLocal("SEDE-SJ");

            var cafe = new Producto("P001", "Café Molido", "Bolsa 500g", "Bebidas", 3500m);
            var arroz = new Producto("P002", "Arroz", "Saco 1kg", "Granos", 1400m);
            var leche = new Producto("P003", "Leche", "Caja 1L", "Lácteos", 950m);

            var itemCafe = new ItemInventarioSede("SEDE-SJ", cafe, 20);
            itemCafe.Reservar(6); // Disponible: 20, Reservada: 6

            var itemArroz = new ItemInventarioSede("SEDE-SJ", arroz, 30);
            itemArroz.Reservar(10); // Disponible: 30, Reservada: 10

            var itemLeche = new ItemInventarioSede("SEDE-SJ", leche, 12); // Sin reservas

            inventario.EstablecerItem(itemCafe);
            inventario.EstablecerItem(itemArroz);
            inventario.EstablecerItem(itemLeche);

            return inventario;
        }

        private static Pedido CrearPedidoPendiente(
            string id,
            string destino,
            params (Producto prod, int cant, decimal precio)[] lineas)
        {
            var items = new ItemPedido[lineas.Length];
            for (int i = 0; i < lineas.Length; i++)
            {
                items[i] = new ItemPedido(lineas[i].prod, lineas[i].cant, lineas[i].precio);
            }

            return new Pedido(id, "SEDE-SJ", destino, items);
        }

        // =========================================================
        // 1. INVENTARIO LOCAL: DESCUENTO CONFIRMADO (CASOS COMUNES)
        // =========================================================

        [Fact]
        public void Comun_DescontarUnidadesConfirmadas_ReduceDisponibleYReservadaPermanentemente()
        {
            // Arrange
            InventarioLocal inventario = CrearInventarioConReservas();

            // Act
            ResultadoDescuentoInventario resultado = inventario.DescontarUnidadesConfirmadas("P001", 4);

            // Assert
            Assert.True(resultado.Exitoso);
            Assert.Equal("P001", resultado.CodigoProducto);
            Assert.Equal(4, resultado.UnidadesDescontadas);
            Assert.Equal(16, resultado.CantidadDisponibleActual); // 20 - 4
            Assert.Equal(2, resultado.CantidadReservadaActual);   // 6 - 4
            Assert.Equal(string.Empty, resultado.Mensaje);

            Assert.True(inventario.TryObtenerItem("P001", out ItemInventarioSede? item));
            Assert.Equal(16, item!.CantidadDisponible);
            Assert.Equal(2, item.CantidadReservada);
        }

        // =========================================================
        // 2. GESTOR PEDIDOS: CONSOLIDAR Y DESPACHAR (CASOS COMUNES)
        // =========================================================

        [Fact]
        public void Comun_ConsolidarYDespacharPedido_DescuentaStockSaleDePendientesYMarcaEntregado()
        {
            // Arrange
            InventarioLocal inventario = CrearInventarioConReservas();
            var servicio = new GestorPedidosService("SEDE-SJ", inventario);

            var cafe = new Producto("P001", "Café Molido", "Bolsa 500g", "Bebidas", 3500m);
            var arroz = new Producto("P002", "Arroz", "Saco 1kg", "Granos", 1400m);

            Pedido pedido1 = CrearPedidoPendiente("PED-001", "Cartago", (cafe, 5, 3500m), (arroz, 4, 1400m));
            Pedido pedido2 = CrearPedidoPendiente("PED-002", "Heredia", (cafe, 1, 3500m));

            servicio.PedidosPendientes.AgregarAlFinal(pedido1);
            servicio.PedidosPendientes.AgregarAlFinal(pedido2);

            // Act
            bool despachado = servicio.ConsolidarYDespacharPedido("PED-001", out string mensajeError);

            // Assert
            Assert.True(despachado);
            Assert.Equal(string.Empty, mensajeError);
            Assert.Equal(EstadoPedido.Entregado, pedido1.Estado);
            Assert.Equal(EstadoPedido.Pendiente, pedido2.Estado);

            // Solo queda PED-002 en pendientes
            Assert.Equal(1, servicio.PedidosPendientes.Cantidad);
            Assert.Equal("PED-002", servicio.PedidosPendientes.ObtenerPrimero().Id);

            // Stock descontado permanentemente
            Assert.True(inventario.TryObtenerItem("P001", out ItemInventarioSede? itemCafe));
            Assert.Equal(15, itemCafe!.CantidadDisponible); // 20 - 5
            Assert.Equal(1, itemCafe.CantidadReservada);    // 6 - 5

            Assert.True(inventario.TryObtenerItem("P002", out ItemInventarioSede? itemArroz));
            Assert.Equal(26, itemArroz!.CantidadDisponible); // 30 - 4
            Assert.Equal(6, itemArroz.CantidadReservada);    // 10 - 4
        }

        // =========================================================
        // 3. CASOS EXTREMOS
        // =========================================================

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Extremo_DescontarCodigoInvalido_RetornaFallido(string? codigoInvalido)
        {
            InventarioLocal inventario = CrearInventarioConReservas();

            ResultadoDescuentoInventario resultado = inventario.DescontarUnidadesConfirmadas(codigoInvalido!, 2);

            Assert.False(resultado.Exitoso);
            Assert.NotEmpty(resultado.Mensaje);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void Extremo_DescontarCantidadCeroONegativa_RetornaFallidoYNoModificaStock(int cantidadInvalida)
        {
            InventarioLocal inventario = CrearInventarioConReservas();

            ResultadoDescuentoInventario resultado = inventario.DescontarUnidadesConfirmadas("P001", cantidadInvalida);

            Assert.False(resultado.Exitoso);
            Assert.NotEmpty(resultado.Mensaje);

            Assert.True(inventario.TryObtenerItem("P001", out ItemInventarioSede? item));
            Assert.Equal(20, item!.CantidadDisponible);
            Assert.Equal(6, item.CantidadReservada);
        }

        [Fact]
        public void Extremo_DescontarMasDeLoReservado_RetornaFallidoYConservaValores()
        {
            // En CrearInventarioConReservas, P001 tiene 6 reservadas
            InventarioLocal inventario = CrearInventarioConReservas();

            ResultadoDescuentoInventario resultado = inventario.DescontarUnidadesConfirmadas("P001", 7);

            Assert.False(resultado.Exitoso);
            Assert.NotEmpty(resultado.Mensaje);

            Assert.True(inventario.TryObtenerItem("P001", out ItemInventarioSede? item));
            Assert.Equal(20, item!.CantidadDisponible);
            Assert.Equal(6, item.CantidadReservada);
        }

        [Fact]
        public void Extremo_ConsolidarPedidoInexistente_RetornaFalseYNoAlteraPendientesNiStock()
        {
            InventarioLocal inventario = CrearInventarioConReservas();
            var servicio = new GestorPedidosService("SEDE-SJ", inventario);

            var cafe = new Producto("P001", "Café Molido", "Bolsa 500g", "Bebidas", 3500m);
            servicio.PedidosPendientes.AgregarAlFinal(
                CrearPedidoPendiente("PED-010", "Cartago", (cafe, 2, 3500m)));

            bool despachado = servicio.ConsolidarYDespacharPedido("PED-NO-EXISTE", out string mensajeError);

            Assert.False(despachado);
            Assert.NotEmpty(mensajeError);
            Assert.Equal(1, servicio.PedidosPendientes.Cantidad);

            Assert.True(inventario.TryObtenerItem("P001", out ItemInventarioSede? item));
            Assert.Equal(20, item!.CantidadDisponible);
            Assert.Equal(6, item.CantidadReservada);
        }

        [Fact]
        public void Extremo_ConsolidarPedidoConReservaInsuficienteEnSegundaLinea_FallaSinConfirmarPrimera()
        {
            // P001 tiene 6 reservadas, pero P003 tiene 0 reservadas
            InventarioLocal inventario = CrearInventarioConReservas();
            var servicio = new GestorPedidosService("SEDE-SJ", inventario);

            var cafe = new Producto("P001", "Café Molido", "Bolsa 500g", "Bebidas", 3500m);
            var leche = new Producto("P003", "Leche", "Caja 1L", "Lácteos", 950m);

            Pedido pedido = CrearPedidoPendiente(
                "PED-020",
                "Cartago",
                (cafe, 3, 3500m),
                (leche, 2, 950m)); // No hay reserva en P003

            servicio.PedidosPendientes.AgregarAlFinal(pedido);

            bool despachado = servicio.ConsolidarYDespacharPedido("PED-020", out string mensajeError);

            Assert.False(despachado);
            Assert.NotEmpty(mensajeError);
            Assert.Equal(EstadoPedido.Pendiente, pedido.Estado);
            Assert.Equal(1, servicio.PedidosPendientes.Cantidad);

            // P001 no debe haberse descontado si falló el pedido completo
            Assert.True(inventario.TryObtenerItem("P001", out ItemInventarioSede? itemCafe));
            Assert.Equal(20, itemCafe!.CantidadDisponible);
            Assert.Equal(6, itemCafe.CantidadReservada);
        }

        [Fact]
        public void Extremo_ConsolidarPedidoYaEntregadoOCancelado_RetornaFalse()
        {
            InventarioLocal inventario = CrearInventarioConReservas();
            var servicio = new GestorPedidosService("SEDE-SJ", inventario);

            var cafe = new Producto("P001", "Café Molido", "Bolsa 500g", "Bebidas", 3500m);
            Pedido pedido = CrearPedidoPendiente("PED-030", "Cartago", (cafe, 2, 3500m));
            pedido.CambiarEstado(EstadoPedido.Entregado);
            servicio.PedidosPendientes.AgregarAlFinal(pedido);

            bool despachado = servicio.ConsolidarYDespacharPedido("PED-030", out string mensajeError);

            Assert.False(despachado);
            Assert.NotEmpty(mensajeError);
        }
    }
}