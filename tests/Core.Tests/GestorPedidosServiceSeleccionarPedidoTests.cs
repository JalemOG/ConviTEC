using System;
using Core;
using DataStructures;
using Xunit;

namespace Core.Tests
{
    public class GestorPedidosServiceSeleccionarPedidoTests
    {
        private static GrafoMatrizAdyacencia CrearGrafoBase()
        {
            var grafo = new GrafoMatrizAdyacencia(10);
            grafo.AgregarArista("San José", "Cartago", 45);
            grafo.AgregarArista("San José", "Heredia", 25);
            grafo.AgregarArista("San José", "Alajuela", 35);
            grafo.AgregarArista("Heredia", "Cartago", 50);
            // "Puntarenas" queda agregado pero desconectado para probar destinos no alcanzables
            grafo.AgregarVertice("Puntarenas");
            return grafo;
        }

        private static InventarioLocal CrearInventarioBase()
        {
            return new InventarioLocal("SEDE-SJ");
        }

        private static Pedido CrearPedidoConDestino(string id, string destino)
        {
            var producto = new Producto("P001", "Café Molido", "Bolsa 500g", "Bebidas", 3500m);
            var items = new[] { new ItemPedido(producto, 1, 3500m) };

            return new Pedido(
                id: id,
                codigoSedeOrigen: "San José",
                destinoEntrega: destino,
                items: items);
        }

        // =========================================================
        // 1. CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_MultiplesPedidosPendientes_SeleccionaElDestinoConMenorTiempoDeTraslado()
        {
            // Arrange
            GrafoMatrizAdyacencia grafo = CrearGrafoBase();
            var service = new GestorPedidosService("San José", CrearInventarioBase(), grafo);

            Pedido pedidoCartago = CrearPedidoConDestino("PED-1", "Cartago");   // 45 min desde San José
            Pedido pedidoHeredia = CrearPedidoConDestino("PED-2", "Heredia");   // 25 min desde San José
            Pedido pedidoAlajuela = CrearPedidoConDestino("PED-3", "Alajuela"); // 35 min desde San José

            service.PedidosPendientes.AgregarAlFinal(pedidoCartago);
            service.PedidosPendientes.AgregarAlFinal(pedidoHeredia);
            service.PedidosPendientes.AgregarAlFinal(pedidoAlajuela);

            var dijkstra = new Dijkstra();
            ResultadoDijkstra resultadoDijkstra = dijkstra.CalcularDesde(grafo, "San José");

            // Act
            ResultadoSeleccionPedido seleccion = service.SeleccionarPedidoMasCercano(grafo, resultadoDijkstra);

            // Assert
            Assert.True(seleccion.TienePedidoSeleccionado);
            Assert.NotNull(seleccion.Pedido);
            Assert.Equal("PED-2", seleccion.Pedido!.Id);
            Assert.Equal("Heredia", seleccion.Pedido.DestinoEntrega);
            Assert.Equal(25, seleccion.TiempoTrasladoMinutos);
        }

        [Fact]
        public void Comun_AlCambiarUbicacionActual_ReevaluaYSeleccionaElNuevoMasCercano()
        {
            // Arrange
            GrafoMatrizAdyacencia grafo = CrearGrafoBase();
            var service = new GestorPedidosService("San José", CrearInventarioBase(), grafo);

            Pedido pedidoCartago = CrearPedidoConDestino("PED-1", "Cartago");
            Pedido pedidoAlajuela = CrearPedidoConDestino("PED-2", "Alajuela");
            service.PedidosPendientes.AgregarAlFinal(pedidoCartago);
            service.PedidosPendientes.AgregarAlFinal(pedidoAlajuela);

            var dijkstra = new Dijkstra();
            ResultadoDijkstra desdeHeredia = dijkstra.CalcularDesde(grafo, "Heredia"); // Cartago=50, Alajuela=55

            // Act
            ResultadoSeleccionPedido seleccion = service.SeleccionarPedidoMasCercano(grafo, desdeHeredia);

            // Assert
            Assert.True(seleccion.TienePedidoSeleccionado);
            Assert.Equal("PED-1", seleccion.Pedido!.Id);
            Assert.Equal(50, seleccion.TiempoTrasladoMinutos);
        }

        // =========================================================
        // 2. CASOS EXTREMOS
        // =========================================================

        [Fact]
        public void Extremo_SinPedidosPendientes_RetornaSinPedidoAlcanzable()
        {
            // Arrange
            GrafoMatrizAdyacencia grafo = CrearGrafoBase();
            var service = new GestorPedidosService("San José", CrearInventarioBase(), grafo);
            var dijkstra = new Dijkstra();
            ResultadoDijkstra resultadoDijkstra = dijkstra.CalcularDesde(grafo, "San José");

            // Act
            ResultadoSeleccionPedido seleccion = service.SeleccionarPedidoMasCercano(grafo, resultadoDijkstra);

            // Assert
            Assert.False(seleccion.TienePedidoSeleccionado);
            Assert.Null(seleccion.Pedido);
            Assert.Equal(0, seleccion.TiempoTrasladoMinutos);
            Assert.False(string.IsNullOrWhiteSpace(seleccion.Motivo));
        }

        [Fact]
        public void Extremo_DestinoDesconectadoOInexistente_OmiteNoAlcanzablesYEligeAlcanzable()
        {
            // Arrange
            GrafoMatrizAdyacencia grafo = CrearGrafoBase();
            var service = new GestorPedidosService("San José", CrearInventarioBase(), grafo);

            Pedido pedidoAislado = CrearPedidoConDestino("PED-AISLADO", "Puntarenas");
            Pedido pedidoInexistente = CrearPedidoConDestino("PED-FANTASMA", "CiudadNoExiste");
            Pedido pedidoValido = CrearPedidoConDestino("PED-VALIDO", "Cartago");

            service.PedidosPendientes.AgregarAlFinal(pedidoAislado);
            service.PedidosPendientes.AgregarAlFinal(pedidoInexistente);
            service.PedidosPendientes.AgregarAlFinal(pedidoValido);

            var dijkstra = new Dijkstra();
            ResultadoDijkstra resultadoDijkstra = dijkstra.CalcularDesde(grafo, "San José");

            // Act
            ResultadoSeleccionPedido seleccion = service.SeleccionarPedidoMasCercano(grafo, resultadoDijkstra);

            // Assert
            Assert.True(seleccion.TienePedidoSeleccionado);
            Assert.Equal("PED-VALIDO", seleccion.Pedido!.Id);
            Assert.Equal(45, seleccion.TiempoTrasladoMinutos);
        }

        [Fact]
        public void Extremo_TodosLosPedidosNoAlcanzables_RetornaSinPedidoAlcanzable()
        {
            // Arrange
            GrafoMatrizAdyacencia grafo = CrearGrafoBase();
            var service = new GestorPedidosService("San José", CrearInventarioBase(), grafo);

            service.PedidosPendientes.AgregarAlFinal(CrearPedidoConDestino("PED-1", "Puntarenas"));
            service.PedidosPendientes.AgregarAlFinal(CrearPedidoConDestino("PED-2", "DestinoInexistente"));

            var dijkstra = new Dijkstra();
            ResultadoDijkstra resultadoDijkstra = dijkstra.CalcularDesde(grafo, "San José");

            // Act
            ResultadoSeleccionPedido seleccion = service.SeleccionarPedidoMasCercano(grafo, resultadoDijkstra);

            // Assert
            Assert.False(seleccion.TienePedidoSeleccionado);
            Assert.Null(seleccion.Pedido);
        }

        [Fact]
        public void Extremo_EmpateEnTiempoMinimo_ConservaElPrimeroRegistrado()
        {
            // Arrange
            var grafo = new GrafoMatrizAdyacencia(6);
            grafo.AgregarArista("Origen", "DestinoA", 30);
            grafo.AgregarArista("Origen", "DestinoB", 30);

            var service = new GestorPedidosService("Origen", CrearInventarioBase(), grafo);
            Pedido primero = CrearPedidoConDestino("PED-PRIMERO", "DestinoA");
            Pedido segundo = CrearPedidoConDestino("PED-SEGUNDO", "DestinoB");

            service.PedidosPendientes.AgregarAlFinal(primero);
            service.PedidosPendientes.AgregarAlFinal(segundo);

            var dijkstra = new Dijkstra();
            ResultadoDijkstra resultadoDijkstra = dijkstra.CalcularDesde(grafo, "Origen");

            // Act
            ResultadoSeleccionPedido seleccion = service.SeleccionarPedidoMasCercano(grafo, resultadoDijkstra);

            // Assert
            Assert.True(seleccion.TienePedidoSeleccionado);
            Assert.Equal("PED-PRIMERO", seleccion.Pedido!.Id);
            Assert.Equal(30, seleccion.TiempoTrasladoMinutos);
        }

        [Fact]
        public void Extremo_SeleccionarNoRetiraPedidoDePendientes()
        {
            // Arrange
            GrafoMatrizAdyacencia grafo = CrearGrafoBase();
            var service = new GestorPedidosService("San José", CrearInventarioBase(), grafo);

            Pedido pedido = CrearPedidoConDestino("PED-1", "Heredia");
            service.PedidosPendientes.AgregarAlFinal(pedido);

            var dijkstra = new Dijkstra();
            ResultadoDijkstra resultadoDijkstra = dijkstra.CalcularDesde(grafo, "San José");

            // Act
            ResultadoSeleccionPedido seleccion = service.SeleccionarPedidoMasCercano(grafo, resultadoDijkstra);

            // Assert
            Assert.True(seleccion.TienePedidoSeleccionado);
            Assert.Equal(1, service.PedidosPendientes.Cantidad);
        }
    }
}