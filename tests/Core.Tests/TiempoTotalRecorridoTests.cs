using System;
using DataStructures;
using Xunit;

namespace Core.Tests
{
    public class TiempoTotalRecorridoTests
    {
        private static InventarioLocal CrearInventarioBase()
        {
            var inventario = new InventarioLocal("SEDE-SJ");
            var producto = new Producto("P001", "Café Tarrazú", "500g", "Bebidas", 4000m);
            var item = new ItemInventarioSede(producto, "SEDE-SJ", 50, 0);
            inventario.EstablecerItem(item);
            return inventario;
        }

        private static Pedido CrearPedido(string id, string destino)
        {
            var producto = new Producto("P001", "Café Tarrazú", "500g", "Bebidas", 4000m);
            var items = new[] { new ItemPedido(producto, 1, 4000m) };
            return new Pedido(id, "SEDE-SJ", destino, items);
        }

        private static GrafoMatrizAdyacencia CrearGrafoTiempos()
        {
            // San José -> Heredia: 15 min
            // Heredia -> Alajuela: 10 min
            // San José -> Cartago: 25 min (desde Alajuela pasando por Heredia y San José: 10 + 15 + 25 = 50 min)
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
        public void Comun_EstadoRecorrido_SumaTiemposDeCadaTramoYMarcaFinalizado()
        {
            // Arrange
            var estado = new EstadoRecorridoEntrega("San José");

            // Act
            estado.RegistrarEntrega("Heredia", 15);
            int acumuladoTrasPrimera = estado.TiempoTotalMinutos;

            estado.RegistrarEntrega("Alajuela", 10);
            int acumuladoTrasSegunda = estado.TiempoTotalMinutos;

            estado.FinalizarRecorrido();

            // Assert
            Assert.Equal(15, acumuladoTrasPrimera);
            Assert.Equal(25, acumuladoTrasSegunda);
            Assert.Equal(25, estado.TiempoTotalMinutos);
            Assert.Equal(2, estado.CantidadEntregasRealizadas);
            Assert.True(estado.Finalizado);
        }

        [Fact]
        public void Comun_EjecutarRecorridoPendientes_RegistraTiempoTotalYFinalizaAlTerminar()
        {
            // Arrange
            GrafoMatrizAdyacencia grafo = CrearGrafoTiempos();
            var service = new GestorPedidosService("San José", CrearInventarioBase(), grafo);

            service.PedidosPendientes.AgregarAlFinal(CrearPedido("PED-1", "Cartago"));
            service.PedidosPendientes.AgregarAlFinal(CrearPedido("PED-2", "Alajuela"));
            service.PedidosPendientes.AgregarAlFinal(CrearPedido("PED-3", "Heredia"));

            var dijkstra = new Dijkstra();

            // Act
            // Tramos: San José->Heredia (15) + Heredia->Alajuela (10) + Alajuela->Cartago (50) = 75 min
            EstadoRecorridoEntrega estado = service.EjecutarRecorridoPendientes(grafo, dijkstra);

            // Assert
            Assert.True(estado.Finalizado);
            Assert.Equal(3, estado.CantidadEntregasRealizadas);
            Assert.Equal(75, estado.TiempoTotalMinutos);
            Assert.Equal("Cartago", estado.UbicacionActual);
        }

        // =========================================================
        // 2. CASOS EXTREMOS
        // =========================================================

        [Fact]
        public void Extremo_SinEntregas_TiempoTotalEsCeroYQuedaFinalizadoAlCerrar()
        {
            // Arrange
            GrafoMatrizAdyacencia grafo = CrearGrafoTiempos();
            var service = new GestorPedidosService("San José", CrearInventarioBase(), grafo);
            var dijkstra = new Dijkstra();

            // Act
            EstadoRecorridoEntrega estado = service.EjecutarRecorridoPendientes(grafo, dijkstra);

            // Assert
            Assert.True(estado.Finalizado);
            Assert.Equal(0, estado.CantidadEntregasRealizadas);
            Assert.Equal(0, estado.TiempoTotalMinutos);
            Assert.Equal("San José", estado.UbicacionActual);
        }

        [Fact]
        public void Extremo_TramoConTiempoCero_NoAlteraSumaAcumulada()
        {
            // Arrange
            var estado = new EstadoRecorridoEntrega("San José");

            // Act
            estado.RegistrarEntrega("Cartago", 30);
            estado.RegistrarEntrega("Cartago", 0);
            estado.FinalizarRecorrido();

            // Assert
            Assert.Equal(30, estado.TiempoTotalMinutos);
            Assert.Equal(2, estado.CantidadEntregasRealizadas);
            Assert.True(estado.Finalizado);
        }

        [Fact]
        public void Extremo_RegistrarEntregaEnRecorridoYaFinalizado_LanzaInvalidOperationException()
        {
            // Arrange
            var estado = new EstadoRecorridoEntrega("San José");
            estado.RegistrarEntrega("Heredia", 15);
            estado.FinalizarRecorrido();

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() =>
                estado.RegistrarEntrega("Alajuela", 10));
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(-30)]
        public void Extremo_TiempoTramoNegativo_LanzaArgumentOutOfRangeException(int tiempoNegativo)
        {
            // Arrange
            var estado = new EstadoRecorridoEntrega("San José");

            // Act & Assert
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                estado.RegistrarEntrega("Heredia", tiempoNegativo));
        }
    }
}