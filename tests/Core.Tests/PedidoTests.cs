using System;
using Core;
using DataStructures;
using Xunit;

namespace Core.Tests
{
    public class PedidoTests
    {
        private static Producto CrearProducto(string codigo = "P001", string nombre = "Café", decimal precio = 2500m) =>
            new(codigo, nombre, "Descripción prueba", "Categoría", precio);

        private static ItemPedido[] CrearItemsValidos() =>
            new[]
            {
                new ItemPedido(CrearProducto("P001", "Café", 2500m), 2, 2500m),
                new ItemPedido(CrearProducto("P002", "Azúcar", 1200m), 3, 1200m)
            };

        // =========================================================
        // 1. ITEM PEDIDO: CASOS COMUNES Y EXTREMOS
        // =========================================================

        [Fact]
        public void Comun_ItemPedidoValido_CalculaSubtotalCorrectamente()
        {
            var producto = CrearProducto("P010", "Arroz", 1500m);

            var item = new ItemPedido(producto, 4, 1500m);

            Assert.Same(producto, item.Producto);
            Assert.Equal(4, item.Cantidad);
            Assert.Equal(1500m, item.PrecioUnitario);
            Assert.Equal(6000m, item.Subtotal);
        }

        [Fact]
        public void Extremo_ItemPedidoProductoNulo_LanzaArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new ItemPedido(null!, 1, 1000m));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void Extremo_ItemPedidoCantidadInvalida_LanzaArgumentOutOfRangeException(int cantidadInvalida)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new ItemPedido(CrearProducto(), cantidadInvalida, 1000m));
        }

        [Fact]
        public void Extremo_ItemPedidoPrecioNegativo_LanzaArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new ItemPedido(CrearProducto(), 2, -1m));
        }

        // =========================================================
        // 2. PEDIDO: CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_PedidoValido_InicializaEstadoPendienteYCalculaMontoTotal()
        {
            var fecha = new DateTime(2026, 11, 30, 10, 30, 0, DateTimeKind.Utc);
            var items = CrearItemsValidos();

            // 2 * 2500 + 3 * 1200 = 5000 + 3600 = 8600
            var pedido = new Pedido(
                " PED-101 ",
                " San José ",
                " Cartago ",
                items,
                new[] { "San José", "Alajuela" },
                fecha);

            Assert.Equal("PED-101", pedido.Id);
            Assert.Equal("San José", pedido.CodigoSedeOrigen);
            Assert.Equal("Cartago", pedido.DestinoEntrega);
            Assert.Equal(fecha, pedido.FechaCreacion);
            Assert.Equal(EstadoPedido.Pendiente, pedido.Estado);
            Assert.Equal(2, pedido.Items.Length);
            Assert.Equal(new[] { "San José", "Alajuela" }, pedido.SedesInvolucradas);
            Assert.Equal(8600m, pedido.MontoTotal);
        }

        [Fact]
        public void Comun_PedidoSinSedesInvolucradas_UsaSedeOrigenPorDefecto()
        {
            var pedido = new Pedido("PED-102", "Limón", "Siquirres", CrearItemsValidos());

            Assert.Single(pedido.SedesInvolucradas);
            Assert.Equal("Limón", pedido.SedesInvolucradas[0]);
        }

        [Fact]
        public void Comun_CambiarEstado_ActualizaEstadoDelPedido()
        {
            var pedido = new Pedido("PED-103", "Alajuela", "Heredia", CrearItemsValidos());

            pedido.CambiarEstado(EstadoPedido.EnRuta);
            Assert.Equal(EstadoPedido.EnRuta, pedido.Estado);

            pedido.CambiarEstado(EstadoPedido.Entregado);
            Assert.Equal(EstadoPedido.Entregado, pedido.Estado);
        }

        // =========================================================
        // 3. PEDIDO: CASOS EXTREMOS E INTEGRACION CON LISTA ENLAZADA
        // =========================================================

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Extremo_PedidoIdInvalido_LanzaArgumentException(string? idInvalido)
        {
            Assert.Throws<ArgumentException>(() =>
                new Pedido(idInvalido!, "San José", "Cartago", CrearItemsValidos()));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Extremo_PedidoOrigenODestinoInvalidos_LanzanArgumentException(string? ubicacionInvalida)
        {
            Assert.Throws<ArgumentException>(() =>
                new Pedido("PED-200", ubicacionInvalida!, "Cartago", CrearItemsValidos()));

            Assert.Throws<ArgumentException>(() =>
                new Pedido("PED-200", "San José", ubicacionInvalida!, CrearItemsValidos()));
        }

        [Fact]
        public void Extremo_PedidoSinItemsONulo_LanzaArgumentException()
        {
            Assert.Throws<ArgumentException>(() =>
                new Pedido("PED-201", "San José", "Cartago", Array.Empty<ItemPedido>()));

            Assert.Throws<ArgumentException>(() =>
                new Pedido("PED-201", "San José", "Cartago", null!));
        }

        [Fact]
        public void Extremo_PedidoConItemNulo_LanzaArgumentException()
        {
            var itemsConNulo = new ItemPedido[]
            {
                new(CrearProducto(), 1, 2500m),
                null!
            };

            Assert.Throws<ArgumentException>(() =>
                new Pedido("PED-202", "San José", "Cartago", itemsConNulo));
        }

        [Fact]
        public void Extremo_IntegracionConListaEnlazada_EncolaConsultaYExtraePedidoPorId()
        {
            var pendientes = new ListaEnlazada<Pedido>();
            var p1 = new Pedido("PED-301", "San José", "Cartago", CrearItemsValidos());
            var p2 = new Pedido("PED-302", "San José", "Heredia", CrearItemsValidos());
            var p3 = new Pedido("PED-303", "San José", "Paraíso", CrearItemsValidos());

            pendientes.AgregarAlFinal(p1);
            pendientes.AgregarAlFinal(p2);
            pendientes.AgregarAlFinal(p3);

            Assert.Equal(3, pendientes.Cantidad);
            Assert.Equal(3, pendientes.ToArray().Length);

            // Despachar PED-302 fuera del orden FIFO y marcarlo como entregado
            bool removido = pendientes.RemoverDonde(p => p.Id == "PED-302", out Pedido? despachado);

            Assert.True(removido);
            Assert.NotNull(despachado);
            despachado!.CambiarEstado(EstadoPedido.Entregado);

            Assert.Equal(EstadoPedido.Entregado, despachado.Estado);
            Assert.Equal(2, pendientes.Cantidad);

            Pedido[] restantes = pendientes.ToArray();
            Assert.Equal(2, restantes.Length);
            Assert.Equal("PED-301", restantes[0].Id);
            Assert.Equal("PED-303", restantes[1].Id);
        }
    }
}