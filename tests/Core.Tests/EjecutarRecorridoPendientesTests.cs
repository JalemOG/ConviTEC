using System;
using DataStructures;
using Xunit;

namespace Core.Tests
{
    public class EjecutarRecorridoPendientesTests
    {
        private static InventarioLocal CrearInventarioBase()
        {
            var inventario = new InventarioLocal("SEDE-SJ");
            var producto = new Producto("P001", "Café Tarrazú", "500g", "Bebidas", 4000m);
            var item = new ItemInventarioSede("SEDE-SJ", producto, 50);
            inventario.EstablecerItem(item);
            return inventario;
        }

        private static Pedido CrearPedido(string id, string destino)
        {
            var producto = new Producto("P001", "Café Tarrazú", "500g", "Bebidas", 4000m);
            var items = new[] { new ItemPedido(producto, 1, 4000m) };
            return new Pedido(id, "SEDE-SJ", destino, items);
        }

        private static GrafoMatrizAdyacencia CrearGrafoReplanificacion()
        {
            // Desde "San José":
            // - "Heredia" está a 15 min
            // - "Cartago" está a 25 min
            // Desde "Heredia":
            // - "Alajuela" está a 10 min (más cerca desde Heredia que ir a Cartago a 25 min desde San José)
            // "Liberia" queda en componente aislado
            var grafo = new GrafoMatrizAdyacencia(5);
            grafo.AgregarArista("San José", "Heredia", 15);
            grafo.AgregarArista("San José", "Cartago", 25);
            grafo.AgregarArista("Heredia", "Alajuela", 10);
            grafo.AgregarVertice("Liberia");
            return grafo;
        }

        // =========================================================
        // 1. CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_RecorridoEncadenado_RecalculaDijkstraDesdeNuevaUbicacionYActualizaOrden()
        {
            // Arrange
            GrafoMatrizAdyacencia grafo = CrearGrafoReplanificacion();
            var service = new GestorPedidosService("San José", CrearInventarioBase(), grafo);

            Pedido pedidoCartago = CrearPedido("PED-1", "Cartago");
            Pedido pedidoAlajuela = CrearPedido("PED-2", "Alajuela");
            Pedido pedidoHeredia = CrearPedido("PED-3", "Heredia");

            service.PedidosPendientes.AgregarAlFinal(pedidoCartago);
            service.PedidosPendientes.AgregarAlFinal(pedidoAlajuela);
            service.PedidosPendientes.AgregarAlFinal(pedidoHeredia);

            var dijkstra = new Dijkstra();

            // Act
            // 1. Desde "San José": Heredia (15) < Cartago (25) < Alajuela (25) -> elige Heredia
            // 2. Desde "Heredia" (RF-21): Alajuela (10) < Cartago (15 + 25 = 40) -> elige Alajuela antes que Cartago
            // 3. Desde "Alajuela" (RF-21): Cartago (10 + 15 + 25 = 50) -> elige Cartago
            EstadoRecorridoEntrega estado = service.EjecutarRecorridoPendientes(grafo, dijkstra);

            // Assert
            Assert.True(service.PedidosPendientes.EstaVacia);
            Assert.Equal(3, estado.CantidadEntregasRealizadas);
            Assert.Equal("Cartago", estado.UbicacionActual);
            Assert.Equal(75, estado.TiempoTotalMinutos);

            Assert.Equal(EstadoPedido.Entregado, pedidoHeredia.Estado);
            Assert.Equal(EstadoPedido.Entregado, pedidoAlajuela.Estado);
            Assert.Equal(EstadoPedido.Entregado, pedidoCartago.Estado);

            string[] visitados = estado.ObtenerDestinosVisitados();
            Assert.Equal(new[] { "Heredia", "Alajuela", "Cartago" }, visitados);
        }

        [Fact]
        public void Comun_DosPedidosMismoDestino_SegundoTieneTiempoCeroTrasLlegarAlDestino()
        {
            // Arrange
            var grafo = new GrafoMatrizAdyacencia(3);
            grafo.AgregarArista("San José", "Cartago", 30);

            var service = new GestorPedidosService("San José", CrearInventarioBase(), grafo);
            Pedido p1 = CrearPedido("PED-10", "Cartago");
            Pedido p2 = CrearPedido("PED-11", "Cartago");

            service.PedidosPendientes.AgregarAlFinal(p1);
            service.PedidosPendientes.AgregarAlFinal(p2);

            var dijkstra = new Dijkstra();

            // Act
            EstadoRecorridoEntrega estado = service.EjecutarRecorridoPendientes(grafo, dijkstra);

            // Assert
            Assert.True(service.PedidosPendientes.EstaVacia);
            Assert.Equal(2, estado.CantidadEntregasRealizadas);
            Assert.Equal("Cartago", estado.UbicacionActual);
            Assert.Equal(30, estado.TiempoTotalMinutos);
            Assert.Equal(EstadoPedido.Entregado, p1.Estado);
            Assert.Equal(EstadoPedido.Entregado, p2.Estado);
        }

        // =========================================================
        // 2. CASOS EXTREMOS
        // =========================================================

        [Fact]
        public void Extremo_SinPedidosPendientes_RetornaEstadoInicialEnSedeSinEntregas()
        {
            // Arrange
            GrafoMatrizAdyacencia grafo = CrearGrafoReplanificacion();
            var service = new GestorPedidosService("San José", CrearInventarioBase(), grafo);
            var dijkstra = new Dijkstra();

            // Act
            EstadoRecorridoEntrega estado = service.EjecutarRecorridoPendientes(grafo, dijkstra);

            // Assert
            Assert.True(service.PedidosPendientes.EstaVacia);
            Assert.Equal("San José", estado.SedeOrigen);
            Assert.Equal("San José", estado.UbicacionActual);
            Assert.Equal(0, estado.TiempoTotalMinutos);
            Assert.Equal(0, estado.CantidadEntregasRealizadas);
        }

        [Fact]
        public void Extremo_DestinoEnComponenteAislado_EntregaAlcanzablesYDetieneSinBucleInfinito()
        {
            // Arrange
            GrafoMatrizAdyacencia grafo = CrearGrafoReplanificacion();
            var service = new GestorPedidosService("San José", CrearInventarioBase(), grafo);

            Pedido pedidoAlcanzable = CrearPedido("PED-20", "Heredia");
            Pedido pedidoAislado = CrearPedido("PED-21", "Liberia");

            service.PedidosPendientes.AgregarAlFinal(pedidoAlcanzable);
            service.PedidosPendientes.AgregarAlFinal(pedidoAislado);

            var dijkstra = new Dijkstra();

            // Act
            EstadoRecorridoEntrega estado = service.EjecutarRecorridoPendientes(grafo, dijkstra);

            // Assert
            Assert.Equal(1, service.PedidosPendientes.Cantidad);
            Assert.Equal(1, estado.CantidadEntregasRealizadas);
            Assert.Equal("Heredia", estado.UbicacionActual);
            Assert.Equal(15, estado.TiempoTotalMinutos);
            Assert.Equal(EstadoPedido.Entregado, pedidoAlcanzable.Estado);
            Assert.Equal(EstadoPedido.Pendiente, pedidoAislado.Estado);
        }

        [Fact]
        public void Extremo_GrafoODijkstraNulos_LanzanArgumentNullException()
        {
            // Arrange
            GrafoMatrizAdyacencia grafo = CrearGrafoReplanificacion();
            var service = new GestorPedidosService("San José", CrearInventarioBase(), grafo);
            var dijkstra = new Dijkstra();

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() =>
                service.EjecutarRecorridoPendientes(null!, dijkstra));

            Assert.Throws<ArgumentNullException>(() =>
                service.EjecutarRecorridoPendientes(grafo, null!));
        }
    }
}