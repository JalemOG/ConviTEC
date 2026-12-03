using System;
using DataStructures;
using Xunit;

namespace Core.Tests
{
    public class SolicitudReservaRemotaTests
    {
        private sealed class PublicadorReservaFake : IPublicadorMensajesReserva
        {
            private SolicitudReservaRemotaDto[] _mensajes;
            public int Cantidad { get; private set; }

            public PublicadorReservaFake(int capacidadInicial = 8)
            {
                _mensajes = new SolicitudReservaRemotaDto[capacidadInicial > 0 ? capacidadInicial : 4];
                Cantidad = 0;
            }

            public void PublicarSolicitudReserva(SolicitudReservaRemotaDto solicitud)
            {
                if (Cantidad == _mensajes.Length)
                {
                    var nuevoArreglo = new SolicitudReservaRemotaDto[_mensajes.Length * 2];
                    for (int i = 0; i < _mensajes.Length; i++)
                    {
                        nuevoArreglo[i] = _mensajes[i];
                    }
                    _mensajes = nuevoArreglo;
                }

                _mensajes[Cantidad] = solicitud;
                Cantidad++;
            }

            public SolicitudReservaRemotaDto Obtener(int indice)
            {
                if (indice < 0 || indice >= Cantidad)
                    throw new ArgumentOutOfRangeException(nameof(indice));

                return _mensajes[indice];
            }
        }

        private static CatalogoGlobalService CrearCatalogoConDisponibilidadRemota()
        {
            var catalogo = new CatalogoGlobalService();

            // Producto P001: disponible en SEDE-LM (4 libres) y en SEDE-SJ (15 libres)
            catalogo.ActualizarDisponibilidadSede(
                codigoSede: "SEDE-LM",
                codigoProducto: "P001",
                nombreProducto: "Café Tarrazú",
                descripcion: "Bolsa 500g",
                categoria: "Bebidas",
                precioUnitario: 4000m,
                unidadesDisponibles: 4,
                unidadesReservadas: 0);

            catalogo.ActualizarDisponibilidadSede(
                codigoSede: "SEDE-SJ",
                codigoProducto: "P001",
                nombreProducto: "Café Tarrazú",
                descripcion: "Bolsa 500g",
                categoria: "Bebidas",
                precioUnitario: 4000m,
                unidadesDisponibles: 15,
                unidadesReservadas: 0);

            // Producto P002: NO existe en SEDE-LM, sí disponible en SEDE-AL (12 libres)
            catalogo.ActualizarDisponibilidadSede(
                codigoSede: "SEDE-AL",
                codigoProducto: "P002",
                nombreProducto: "Arroz Premium",
                descripcion: "Saco 2kg",
                categoria: "Granos",
                precioUnitario: 2500m,
                unidadesDisponibles: 12,
                unidadesReservadas: 0);

            return catalogo;
        }

        private static InventarioLocal CrearInventarioLocalLimon()
        {
            var inventario = new InventarioLocal("SEDE-LM");
            var prod1 = new Producto("P001", "Café Tarrazú", "Bolsa 500g", "Bebidas", 4000m);
            inventario.EstablecerItem(new ItemInventarioSede(prod1, "SEDE-LM", 4, 0));
            return inventario;
        }

        // =========================================================
        // 1. CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_ProductoNoExisteEnInventarioLocal_EnviaSolicitudReservaASedeRemota()
        {
            // Arrange
            InventarioLocal inventarioLocal = CrearInventarioLocalLimon();
            CatalogoGlobalService catalogoGlobal = CrearCatalogoConDisponibilidadRemota();
            var publicador = new PublicadorReservaFake();
            var relojFijo = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc);

            var service = new GestorPedidosService(
                codigoSede: "SEDE-LM",
                inventarioLocal: inventarioLocal,
                reloj: () => relojFijo,
                publicadorReservas: publicador,
                catalogoGlobal: catalogoGlobal,
                generadorIdSolicitud: () => "SOL-001");

            var solicitud = new SolicitudCrearPedido(
                "Siquirres",
                new[] { new SolicitudItemPedido("P002", 6) },
                "SEDE-LM");

            // Act
            ResultadoCreacionPedido resultado = service.CrearPedido(solicitud);

            // Assert
            Assert.True(resultado.Exitoso);
            Assert.NotNull(resultado.Pedido);
            Assert.Equal(1, publicador.Cantidad);

            SolicitudReservaRemotaDto mensaje = publicador.Obtener(0);
            Assert.Equal("SOL-001", mensaje.IdSolicitudReserva);
            Assert.Equal(resultado.Pedido!.Id, mensaje.IdPedido);
            Assert.Equal("SEDE-LM", mensaje.CodigoSedeSolicitante);
            Assert.Equal("SEDE-AL", mensaje.CodigoSedeDestino);
            Assert.Equal("P002", mensaje.CodigoProducto);
            Assert.Equal(6, mensaje.CantidadSolicitada);
            Assert.Equal("Siquirres", mensaje.DestinoEntrega);
            Assert.Equal(relojFijo, mensaje.FechaSolicitudUtc);
        }

        [Fact]
        public void Comun_StockLocalInsuficiente_ReservaLocalmenteYEnviaSolicitudPorFaltante()
        {
            // Arrange
            InventarioLocal inventarioLocal = CrearInventarioLocalLimon(); // Tiene 4 libres de P001
            CatalogoGlobalService catalogoGlobal = CrearCatalogoConDisponibilidadRemota(); // SEDE-SJ tiene 15 libres
            var publicador = new PublicadorReservaFake();

            var service = new GestorPedidosService(
                codigoSede: "SEDE-LM",
                inventarioLocal: inventarioLocal,
                publicadorReservas: publicador,
                catalogoGlobal: catalogoGlobal);

            var solicitud = new SolicitudCrearPedido(
                "Limón",
                new[] { new SolicitudItemPedido("P001", 10) },
                "SEDE-LM");

            // Act
            ResultadoCreacionPedido resultado = service.CrearPedido(solicitud);

            // Assert
            Assert.True(resultado.Exitoso);
            Assert.True(inventarioLocal.TryObtenerItem("P001", out ItemInventarioSede? itemLocal));
            Assert.Equal(4, itemLocal!.CantidadDisponible);
            Assert.Equal(4, itemLocal.CantidadReservada);

            Assert.Equal(1, publicador.Cantidad);
            SolicitudReservaRemotaDto mensaje = publicador.Obtener(0);
            Assert.Equal("SEDE-LM", mensaje.CodigoSedeSolicitante);
            Assert.Equal("SEDE-SJ", mensaje.CodigoSedeDestino);
            Assert.Equal("P001", mensaje.CodigoProducto);
            Assert.Equal(6, mensaje.CantidadSolicitada);
        }

        // =========================================================
        // 2. CASOS EXTREMOS
        // =========================================================

        [Fact]
        public void Extremo_StockLocalCubreTodoElPedido_NoEnviaMensajesRemotos()
        {
            // Arrange
            InventarioLocal inventarioLocal = CrearInventarioLocalLimon(); // Tiene 4 libres de P001
            CatalogoGlobalService catalogoGlobal = CrearCatalogoConDisponibilidadRemota();
            var publicador = new PublicadorReservaFake();

            var service = new GestorPedidosService(
                codigoSede: "SEDE-LM",
                inventarioLocal: inventarioLocal,
                publicadorReservas: publicador,
                catalogoGlobal: catalogoGlobal);

            var solicitud = new SolicitudCrearPedido(
                "Limón",
                new[] { new SolicitudItemPedido("P001", 3) },
                "SEDE-LM");

            // Act
            ResultadoCreacionPedido resultado = service.CrearPedido(solicitud);

            // Assert
            Assert.True(resultado.Exitoso);
            Assert.Equal(0, publicador.Cantidad);
        }

        [Fact]
        public void Extremo_SinPublicadorConfigurado_NoFallaYCreaPedido()
        {
            // Arrange
            InventarioLocal inventarioLocal = CrearInventarioLocalLimon();
            CatalogoGlobalService catalogoGlobal = CrearCatalogoConDisponibilidadRemota();

            var service = new GestorPedidosService(
                codigoSede: "SEDE-LM",
                inventarioLocal: inventarioLocal,
                publicadorReservas: null,
                catalogoGlobal: catalogoGlobal);

            var solicitud = new SolicitudCrearPedido(
                "Limón",
                new[] { new SolicitudItemPedido("P002", 2) },
                "SEDE-LM");

            // Act
            ResultadoCreacionPedido resultado = service.CrearPedido(solicitud);

            // Assert
            Assert.True(resultado.Exitoso);
            Assert.NotNull(resultado.Pedido);
        }

        [Fact]
        public void Extremo_DtoSolicitudReservaConCantidadCeroONegativa_LanzaArgumentOutOfRangeException()
        {
            DateTime fecha = new DateTime(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc);

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new SolicitudReservaRemotaDto(
                    "SOL-1",
                    "PED-1",
                    "SEDE-LM",
                    "SEDE-SJ",
                    "P001",
                    0,
                    "Limón",
                    fecha));

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new SolicitudReservaRemotaDto(
                    "SOL-1",
                    "PED-1",
                    "SEDE-LM",
                    "SEDE-SJ",
                    "P001",
                    -5,
                    "Limón",
                    fecha));
        }
    }
}