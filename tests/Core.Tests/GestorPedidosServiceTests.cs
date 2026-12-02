using System;
using Core;
using DataStructures;
using Xunit;

namespace Core.Tests
{
    public class GestorPedidosServiceTests
    {
        private static InventarioLocal CrearInventarioConProductos()
        {
            var inventario = new InventarioLocal("SEDE-SJ");

            var cafe = new Producto("P001", "Café Molido", "Bolsa 500g", "Bebidas", 3500m);
            var arroz = new Producto("P002", "Arroz", "Saco 1kg", "Granos", 1400m);
            var leche = new Producto("P003", "Leche", "Caja 1L", "Lácteos", 950m);

            inventario.EstablecerItem(new ItemInventarioSede("SEDE-SJ", cafe, 20));
            inventario.EstablecerItem(new ItemInventarioSede("SEDE-SJ", arroz, 50));
            inventario.EstablecerItem(new ItemInventarioSede("SEDE-SJ", leche, 15));

            return inventario;
        }

        // =========================================================
        // 1. CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_CrearPedidoValido_CreaPedidoPendienteYLoEncolaEnListaEnlazada()
        {
            // Arrange
            InventarioLocal inventario = CrearInventarioConProductos();
            var fechaFija = new DateTime(2026, 12, 1, 14, 15, 0, DateTimeKind.Utc);
            var servicio = new GestorPedidosService("SEDE-SJ", inventario, reloj: () => fechaFija);

            var solicitud = new SolicitudCrearPedido(
                codigoSedeOrigen: "SEDE-SJ",
                destinoEntrega: "Cartago",
                items: new[]
                {
                    new SolicitudItemPedido("P001", 2), // 2 * 3500 = 7000
                    new SolicitudItemPedido("P002", 3)  // 3 * 1400 = 4200
                });

            // Act
            ResultadoCreacionPedido resultado = servicio.CrearPedido(solicitud);

            // Assert
            Assert.True(resultado.Exitoso);
            Assert.NotNull(resultado.Pedido);
            Assert.Equal(string.Empty, resultado.MotivoRechazo);

            Pedido pedido = resultado.Pedido!;
            Assert.Equal("SED-20261201-0001", pedido.Id);
            Assert.Equal("SEDE-SJ", pedido.CodigoSedeOrigen);
            Assert.Equal("Cartago", pedido.DestinoEntrega);
            Assert.Equal(fechaFija, pedido.FechaCreacion);
            Assert.Equal(EstadoPedido.Pendiente, pedido.Estado);
            Assert.Equal(2, pedido.Items.Length);
            Assert.Equal(11200m, pedido.MontoTotal);

            // Verificar integración con ListaEnlazada<Pedido> (RF-06)
            Assert.Equal(1, servicio.PedidosPendientes.Cantidad);
            Assert.Equal(1, servicio.HistorialPedidos.Cantidad);
            Assert.Same(pedido, servicio.PedidosPendientes.ObtenerPrimero());
        }

        [Fact]
        public void Comun_MultiplesPedidosConsecutivos_GeneranCorrelativoYConservanOrden()
        {
            // Arrange
            InventarioLocal inventario = CrearInventarioConProductos();
            var fecha = new DateTime(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);
            var servicio = new GestorPedidosService("SEDE-SJ", inventario, reloj: () => fecha);

            // Act
            ResultadoCreacionPedido r1 = servicio.CrearPedido(new SolicitudCrearPedido(
                "SEDE-SJ", "Heredia", new[] { new SolicitudItemPedido("P003", 1) }));
            ResultadoCreacionPedido r2 = servicio.CrearPedido(new SolicitudCrearPedido(
                "SEDE-SJ", "Paraíso", new[] { new SolicitudItemPedido("P003", 2) }));

            // Assert
            Assert.True(r1.Exitoso);
            Assert.True(r2.Exitoso);
            Assert.Equal("SED-20261201-0001", r1.Pedido!.Id);
            Assert.Equal("SED-20261201-0002", r2.Pedido!.Id);

            Pedido[] enCola = servicio.PedidosPendientes.ToArray();
            Assert.Equal(2, enCola.Length);
            Assert.Equal("SED-20261201-0001", enCola[0].Id);
            Assert.Equal("SED-20261201-0002", enCola[1].Id);
        }

        // =========================================================
        // 2. CASOS EXTREMOS
        // =========================================================

        [Fact]
        public void Extremo_SolicitudNulaDestinoVacioOSinItems_RechazaSinAlterarListas()
        {
            // Arrange
            InventarioLocal inventario = CrearInventarioConProductos();
            var servicio = new GestorPedidosService("SEDE-SJ", inventario);

            // Act
            ResultadoCreacionPedido resNula = servicio.CrearPedido(null);
            ResultadoCreacionPedido resSinDestino = servicio.CrearPedido(
                new SolicitudCrearPedido("SEDE-SJ", "   ", new[] { new SolicitudItemPedido("P001", 1) }));
            ResultadoCreacionPedido resSinItems = servicio.CrearPedido(
                new SolicitudCrearPedido("SEDE-SJ", "Cartago", Array.Empty<SolicitudItemPedido>()));

            // Assert
            Assert.False(resNula.Exitoso);
            Assert.Null(resNula.Pedido);
            Assert.NotEmpty(resNula.MotivoRechazo);

            Assert.False(resSinDestino.Exitoso);
            Assert.Null(resSinDestino.Pedido);
            Assert.NotEmpty(resSinDestino.MotivoRechazo);

            Assert.False(resSinItems.Exitoso);
            Assert.Null(resSinItems.Pedido);
            Assert.NotEmpty(resSinItems.MotivoRechazo);

            Assert.True(servicio.PedidosPendientes.EstaVacia);
            Assert.True(servicio.HistorialPedidos.EstaVacia);
        }

        [Fact]
        public void Extremo_ProductoInexistenteEnInventarioLocal_RechazaElPedido()
        {
            // Arrange
            InventarioLocal inventario = CrearInventarioConProductos();
            var servicio = new GestorPedidosService("SEDE-SJ", inventario);

            var solicitud = new SolicitudCrearPedido(
                "SEDE-SJ",
                "Alajuela",
                new[]
                {
                    new SolicitudItemPedido("P001", 1),
                    new SolicitudItemPedido("P999", 2)
                });

            // Act
            ResultadoCreacionPedido resultado = servicio.CrearPedido(solicitud);

            // Assert
            Assert.False(resultado.Exitoso);
            Assert.Null(resultado.Pedido);
            Assert.Contains("P999", resultado.MotivoRechazo);
            Assert.Equal(0, servicio.PedidosPendientes.Cantidad);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-4)]
        public void Extremo_CantidadCeroONegativa_RechazaElPedido(int cantidadInvalida)
        {
            // Arrange
            InventarioLocal inventario = CrearInventarioConProductos();
            var servicio = new GestorPedidosService("SEDE-SJ", inventario);

            var solicitud = new SolicitudCrearPedido(
                "SEDE-SJ",
                "Cartago",
                new[] { new SolicitudItemPedido("P001", cantidadInvalida) });

            // Act
            ResultadoCreacionPedido resultado = servicio.CrearPedido(solicitud);

            // Assert
            Assert.False(resultado.Exitoso);
            Assert.Null(resultado.Pedido);
            Assert.NotEmpty(resultado.MotivoRechazo);
            Assert.True(servicio.PedidosPendientes.EstaVacia);
        }

        [Fact]
        public void Extremo_LineasDuplicadasConEspaciosYMayusculas_ConsolidaCantidadesEnUnaLinea()
        {
            // Arrange
            InventarioLocal inventario = CrearInventarioConProductos();
            var servicio = new GestorPedidosService("SEDE-SJ", inventario);

            var solicitud = new SolicitudCrearPedido(
                "SEDE-SJ",
                "  Turrialba  ",
                new[]
                {
                    new SolicitudItemPedido(" p001 ", 2),
                    new SolicitudItemPedido("P001", 3)
                });

            // Act
            ResultadoCreacionPedido resultado = servicio.CrearPedido(solicitud);

            // Assert
            Assert.True(resultado.Exitoso);
            Assert.NotNull(resultado.Pedido);

            Pedido pedido = resultado.Pedido!;
            Assert.Equal("Turrialba", pedido.DestinoEntrega);
            Assert.Single(pedido.Items);
            Assert.Equal("P001", pedido.Items[0].Producto.Codigo);
            Assert.Equal(5, pedido.Items[0].Cantidad);
            Assert.Equal(3500m, pedido.Items[0].PrecioUnitario);
            Assert.Equal(17500m, pedido.MontoTotal);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Extremo_ConstructorConCodigoSedeInvalido_LanzaArgumentException(string? codigoSedeInvalido)
        {
            InventarioLocal inventario = CrearInventarioConProductos();

            Assert.Throws<ArgumentException>(() =>
                new GestorPedidosService(codigoSedeInvalido!, inventario));
        }

        [Fact]
        public void Extremo_ConstructorConInventarioNulo_LanzaArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new GestorPedidosService("SEDE-SJ", null!));
        }
    }
}