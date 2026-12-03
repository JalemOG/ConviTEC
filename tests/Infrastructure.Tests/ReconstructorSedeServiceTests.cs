using System;
using Core;
using DataStructures;
using Xunit;

namespace Core.Tests
{
    public class ReconstructorSedeServiceTests
    {
        // =========================================================
        // 1. CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_ReconstruirSedeCompleta_PueblaInventarioPedidosPendientesYVentas()
        {
            var servicio = new ReconstructorSedeService();

            var inventario = new[]
            {
                new DatosReconstruccionInventarioItem("P001", "Café Tarrazú", "500g", "Bebidas", 4000m, 30, 5),
                new DatosReconstruccionInventarioItem("P002", "Arroz", "1kg", "Granos", 1500m, 20, 0)
            };

            var pedidos = new[]
            {
                new DatosReconstruccionPedido(
                    "PED-1",
                    new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc),
                    "SEDE-SJ",
                    "Cartago",
                    "Pendiente",
                    null,
                    new[] { "SEDE-SJ" },
                    new[] { new DatosReconstruccionLinea("P001", "Café Tarrazú", "500g", "Bebidas", 2, 4000m) }),
                new DatosReconstruccionPedido(
                    "PED-2",
                    new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc),
                    "SEDE-SJ",
                    "Heredia",
                    "Entregado",
                    20,
                    new[] { "SEDE-SJ" },
                    new[] { new DatosReconstruccionLinea("P002", "Arroz", "1kg", "Granos", 3, 1500m) })
            };

            var ventas = new[]
            {
                new DatosReconstruccionVenta(
                    "VTA-1",
                    "PED-2",
                    new DateTime(2026, 12, 1, 8, 20, 0, DateTimeKind.Utc),
                    "SEDE-SJ",
                    "Heredia",
                    20,
                    4500m,
                    new[] { new DatosReconstruccionLinea("P002", "Arroz", "1kg", "Granos", 3, 1500m) })
            };

            EstadoSedeReconstruido estado = servicio.Reconstruir("SEDE-SJ", inventario, pedidos, ventas);

            Assert.Equal("SEDE-SJ", estado.CodigoSede);
            Assert.True(estado.InventarioLocal.TryObtenerItem("P001", out ItemInventarioSede? itemCafe));
            Assert.Equal(30, itemCafe!.CantidadDisponible);
            Assert.Equal(5, itemCafe.CantidadReservada);

            Assert.Equal(2, estado.HistorialPedidos.Cantidad);
            Assert.Equal(1, estado.PedidosPendientes.Cantidad);
            Assert.Equal("PED-1", estado.PedidosPendientes.ObtenerPrimero().Id);

            Pedido[] todosPedidos = estado.HistorialPedidos.ToArray();
            Assert.Equal(EstadoPedido.Entregado, todosPedidos[1].Estado);
            Assert.Equal(20, todosPedidos[1].MinutosTraslado);

            Assert.Equal(1, estado.Ventas.Cantidad);
            VentaRegistrada venta = estado.Ventas.ObtenerPrimero();
            Assert.Equal("VTA-1", venta.IdVenta);
            Assert.Equal(4500m, venta.MontoTotal);
        }

        // =========================================================
        // 2. CASOS EXTREMOS
        // =========================================================

        [Fact]
        public void Extremo_ArreglosVaciosONulos_RetornaEstructurasVaciasSinError()
        {
            var servicio = new ReconstructorSedeService();

            EstadoSedeReconstruido estado = servicio.Reconstruir("SEDE-LM", null, Array.Empty<DatosReconstruccionPedido>(), null);

            Assert.Equal("SEDE-LM", estado.CodigoSede);
            Assert.Empty(estado.InventarioLocal.ObtenerListadoInventario());
            Assert.True(estado.HistorialPedidos.EstaVacia);
            Assert.True(estado.PedidosPendientes.EstaVacia);
            Assert.True(estado.Ventas.EstaVacia);
        }

        [Fact]
        public void Extremo_IdsDuplicadosOEstadoInvalido_LanzaExcepcion()
        {
            var servicio = new ReconstructorSedeService();

            var lineaValida = new[] { new DatosReconstruccionLinea("P001", "Café", "500g", "Bebidas", 1, 4000m) };

            var pedidosDuplicados = new[]
            {
                new DatosReconstruccionPedido("PED-DUP", DateTime.UtcNow, "SEDE-SJ", "Cartago", "Pendiente", null, null, lineaValida),
                new DatosReconstruccionPedido("PED-DUP", DateTime.UtcNow, "SEDE-SJ", "Heredia", "Pendiente", null, null, lineaValida)
            };

            Assert.Throws<InvalidOperationException>(() =>
                servicio.Reconstruir("SEDE-SJ", null, pedidosDuplicados, null));

            var pedidoEstadoInvalido = new[]
            {
                new DatosReconstruccionPedido("PED-BAD", DateTime.UtcNow, "SEDE-SJ", "Cartago", "EstadoInventado", null, null, lineaValida)
            };

            Assert.Throws<FormatException>(() =>
                servicio.Reconstruir("SEDE-SJ", null, pedidoEstadoInvalido, null));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Extremo_CodigoSedeInvalido_LanzaArgumentException(string? sedeInvalida)
        {
            var servicio = new ReconstructorSedeService();

            Assert.Throws<ArgumentException>(() =>
                servicio.Reconstruir(sedeInvalida!, null, null, null));
        }
    }
}