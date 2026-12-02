using System;
using Core;
using DataStructures;
using Xunit;

namespace Core.Tests
{
    public class RechazoPedidoComponenteAisladoTests
    {
        private static GrafoMatrizAdyacencia CrearRedConComponenteAislado()
        {
            var grafo = new GrafoMatrizAdyacencia(13);

            // Componente principal
            grafo.AgregarArista("Puntarenas", "Orotina", 45);
            grafo.AgregarArista("Puntarenas", "Alajuela", 80);
            grafo.AgregarArista("Orotina", "Alajuela", 55);
            grafo.AgregarArista("Alajuela", "San José", 35);
            grafo.AgregarArista("Alajuela", "Heredia", 20);
            grafo.AgregarArista("San José", "Heredia", 20);
            grafo.AgregarArista("San José", "Cartago", 45);
            grafo.AgregarArista("Cartago", "Paraíso", 15);
            grafo.AgregarArista("Paraíso", "Turrialba", 45);
            grafo.AgregarArista("San José", "Guápiles", 70);
            grafo.AgregarArista("Guápiles", "Siquirres", 55);
            grafo.AgregarArista("Siquirres", "Limón", 65);
            grafo.AgregarArista("Turrialba", "Limón", 75);
            grafo.AgregarArista("Guápiles", "Turrialba", 80);

            // Componente aislado (Guanacaste)
            grafo.AgregarArista("Liberia", "Cañas", 65);

            return grafo;
        }

        private static InventarioLocal CrearInventarioSede(string codigoSede)
        {
            var inventario = new InventarioLocal(codigoSede);
            var cafe = new Producto("P001", "Café Molido", "Bolsa 500g", "Bebidas", 3500m);
            var arroz = new Producto("P002", "Arroz", "Saco 1kg", "Granos", 1400m);

            inventario.EstablecerItem(new ItemInventarioSede(codigoSede, cafe, 25));
            inventario.EstablecerItem(new ItemInventarioSede(codigoSede, arroz, 40));

            return inventario;
        }

        // =========================================================
        // 1. CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_DestinoEnComponenteAisladoGuanacaste_RechazaEInformaSinEncoalar()
        {
            // Arrange
            GrafoMatrizAdyacencia grafo = CrearRedConComponenteAislado();
            InventarioLocal inventario = CrearInventarioSede("SEDE-SJ");
            var servicio = new GestorPedidosService("San José", inventario, grafo);

            var solicitud = new SolicitudCrearPedido(
                codigoSedeOrigen: "San José",
                destinoEntrega: "Liberia",
                items: new[] { new SolicitudItemPedido("P001", 2) });

            // Act
            ResultadoCreacionPedido resultado = servicio.CrearPedido(solicitud);

            // Assert
            Assert.False(resultado.Exitoso);
            Assert.Null(resultado.Pedido);
            Assert.NotEmpty(resultado.MotivoRechazo);
            Assert.Contains("Liberia", resultado.MotivoRechazo);
            Assert.True(servicio.PedidosPendientes.EstaVacia);
            Assert.True(servicio.HistorialPedidos.EstaVacia);
        }

        [Fact]
        public void Comun_DestinoAlcanzableEnMismoComponente_CreaPedidoYLoRegistra()
        {
            // Arrange
            GrafoMatrizAdyacencia grafo = CrearRedConComponenteAislado();
            InventarioLocal inventario = CrearInventarioSede("SEDE-SJ");
            var servicio = new GestorPedidosService("San José", inventario, grafo);

            var solicitud = new SolicitudCrearPedido(
                codigoSedeOrigen: "San José",
                destinoEntrega: "Limón",
                items: new[] { new SolicitudItemPedido("P002", 3) });

            // Act
            ResultadoCreacionPedido resultado = servicio.CrearPedido(solicitud);

            // Assert
            Assert.True(resultado.Exitoso);
            Assert.NotNull(resultado.Pedido);
            Assert.Equal(string.Empty, resultado.MotivoRechazo);
            Assert.Equal("Limón", resultado.Pedido!.DestinoEntrega);
            Assert.Equal(1, servicio.PedidosPendientes.Cantidad);
            Assert.Equal(1, servicio.HistorialPedidos.Cantidad);
        }

        // =========================================================
        // 2. CASOS EXTREMOS
        // =========================================================

        [Theory]
        [InlineData("Cañas")]
        [InlineData("  Liberia  ")]
        [InlineData("DestinoInexistente")]
        public void Extremo_DestinoAisladoOInexistente_NoAlteraPedidosExistentes(string destinoRechazado)
        {
            // Arrange
            GrafoMatrizAdyacencia grafo = CrearRedConComponenteAislado();
            InventarioLocal inventario = CrearInventarioSede("SEDE-SJ");
            var servicio = new GestorPedidosService("San José", inventario, grafo);

            ResultadoCreacionPedido pedidoValido = servicio.CrearPedido(
                new SolicitudCrearPedido("San José", "Cartago", new[] { new SolicitudItemPedido("P001", 1) }));
            Assert.True(pedidoValido.Exitoso);

            // Act
            ResultadoCreacionPedido rechazado = servicio.CrearPedido(
                new SolicitudCrearPedido("San José", destinoRechazado, new[] { new SolicitudItemPedido("P001", 2) }));

            // Assert
            Assert.False(rechazado.Exitoso);
            Assert.Null(rechazado.Pedido);
            Assert.NotEmpty(rechazado.MotivoRechazo);
            Assert.Equal(1, servicio.PedidosPendientes.Cantidad);
            Assert.Equal(1, servicio.HistorialPedidos.Cantidad);
        }

        [Fact]
        public void Extremo_SedeEnGuanacasteHaciaDestinoFueraDelComponente_RechazaAutomaticamente()
        {
            // Arrange
            GrafoMatrizAdyacencia grafo = CrearRedConComponenteAislado();
            InventarioLocal inventario = CrearInventarioSede("SEDE-LI");
            var servicio = new GestorPedidosService("Liberia", inventario, grafo);

            var solicitud = new SolicitudCrearPedido(
                codigoSedeOrigen: "Liberia",
                destinoEntrega: "San José",
                items: new[] { new SolicitudItemPedido("P001", 1) });

            // Act
            ResultadoCreacionPedido resultado = servicio.CrearPedido(solicitud);

            // Assert
            Assert.False(resultado.Exitoso);
            Assert.Null(resultado.Pedido);
            Assert.NotEmpty(resultado.MotivoRechazo);
            Assert.Equal(0, servicio.PedidosPendientes.Cantidad);
        }
    }
}