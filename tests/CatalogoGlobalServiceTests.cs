using System;
using Core;
using Xunit;

namespace Core.Tests
{
    public class CatalogoGlobalServiceTests
    {
        private static string[] SedesConviTec() =>
            new[] { "SEDE-SJ", "SEDE-AL", "SEDE-LM", "SEDE-GU" };

        private static Producto CrearProducto(
            string codigo,
            string nombre,
            string categoria,
            decimal precio) =>
            new(codigo, nombre, $"Descripción {nombre}", categoria, precio);

        // =========================================================
        // 1. CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_ConsolidarProductoEnCuatroSedes_CalculaTotalesYDesglosePorSede()
        {
            // Arrange
            var servicio = new CatalogoGlobalService(SedesConviTec());
            Producto cafe = CrearProducto("P001", "Café Tarrazú", "Bebidas", 4000m);

            // Act
            Assert.True(servicio.ActualizarDisponibilidadSede("SEDE-SJ", cafe, 10, 2));
            Assert.True(servicio.ActualizarDisponibilidadSede("SEDE-AL", cafe, 5, 1));
            Assert.True(servicio.ActualizarDisponibilidadSede("SEDE-LM", cafe, 0, 0));
            Assert.True(servicio.ActualizarDisponibilidadSede("SEDE-GU", cafe, 15, 3));

            ResumenCatalogoGlobalDto[] catalogo = servicio.ObtenerCatalogoGlobal();

            // Assert
            Assert.Single(catalogo);
            ResumenCatalogoGlobalDto dto = catalogo[0];
            Assert.Equal("P001", dto.CodigoProducto);
            Assert.Equal("Café Tarrazú", dto.NombreProducto);
            Assert.Equal("Bebidas", dto.Categoria);
            Assert.Equal(4000m, dto.Precio);
            Assert.Equal(30, dto.TotalUnidadesDisponibles); // 10 + 5 + 0 + 15
            Assert.Equal(6, dto.TotalUnidadesReservadas);    // 2 + 1 + 0 + 3

            Assert.Equal(4, dto.DisponibilidadPorSede.Length);
            Assert.Equal("SEDE-SJ", dto.DisponibilidadPorSede[0].CodigoSede);
            Assert.Equal(10, dto.DisponibilidadPorSede[0].UnidadesDisponibles);
            Assert.Equal(2, dto.DisponibilidadPorSede[0].UnidadesReservadas);

            Assert.Equal("SEDE-GU", dto.DisponibilidadPorSede[3].CodigoSede);
            Assert.Equal(15, dto.DisponibilidadPorSede[3].UnidadesDisponibles);
            Assert.Equal(3, dto.DisponibilidadPorSede[3].UnidadesReservadas);
        }

        [Fact]
        public void Comun_MultiplesProductosInsertadosEnDesorden_RetornaOrdenadosPorCodigo()
        {
            // Arrange
            var servicio = new CatalogoGlobalService(SedesConviTec());
            Producto arroz = CrearProducto("P010", "Arroz", "Granos", 1450m);
            Producto cafe = CrearProducto("P002", "Café Molido", "Bebidas", 3600m);
            Producto leche = CrearProducto("P007", "Leche", "Lácteos", 950m);

            servicio.ActualizarDisponibilidadSede("SEDE-SJ", arroz, 20);
            servicio.ActualizarDisponibilidadSede("SEDE-AL", cafe, 12);
            servicio.ActualizarDisponibilidadSede("SEDE-LM", leche, 8);

            // Act
            ResumenCatalogoGlobalDto[] catalogo = servicio.ObtenerCatalogoGlobal();

            // Assert
            Assert.Equal(3, catalogo.Length);
            Assert.Equal("P002", catalogo[0].CodigoProducto);
            Assert.Equal("P007", catalogo[1].CodigoProducto);
            Assert.Equal("P010", catalogo[2].CodigoProducto);
        }

        [Fact]
        public void Comun_SincronizarDesdeInventarioLocal_CargaStockYReservasDeLaSedePropia()
        {
            // Arrange
            var inventarioSj = new InventarioLocal("SEDE-SJ");
            Producto cafe = CrearProducto("P001", "Café Molido", "Bebidas", 3500m);
            var itemCafe = new ItemInventarioSede("SEDE-SJ", cafe, 25);
            itemCafe.Reservar(5);
            inventarioSj.EstablecerItem(itemCafe);

            var servicio = new CatalogoGlobalService(SedesConviTec());

            // Act
            servicio.SincronizarDesdeInventarioLocal(inventarioSj);

            // Assert
            Assert.True(servicio.TryObtenerProducto(" p001 ", out ResumenCatalogoGlobalDto? dto));
            Assert.NotNull(dto);
            Assert.Equal(25, dto!.TotalUnidadesDisponibles);
            Assert.Equal(5, dto.TotalUnidadesReservadas);
            Assert.Equal(25, dto.DisponibilidadPorSede[0].UnidadesDisponibles);
            Assert.Equal(0, dto.DisponibilidadPorSede[1].UnidadesDisponibles);
            Assert.Equal(0, dto.DisponibilidadPorSede[2].UnidadesDisponibles);
            Assert.Equal(0, dto.DisponibilidadPorSede[3].UnidadesDisponibles);
        }

        // =========================================================
        // 2. CASOS EXTREMOS
        // =========================================================

        [Fact]
        public void Extremo_CatalogoVacio_RetornaArregloVacioYTryObtenerRetornaFalse()
        {
            // Arrange
            var servicio = new CatalogoGlobalService(SedesConviTec());

            // Act
            ResumenCatalogoGlobalDto[] catalogo = servicio.ObtenerCatalogoGlobal();
            bool encontrado = servicio.TryObtenerProducto("P001", out ResumenCatalogoGlobalDto? dto);

            // Assert
            Assert.NotNull(catalogo);
            Assert.Empty(catalogo);
            Assert.False(encontrado);
            Assert.Null(dto);
        }

        [Fact]
        public void Extremo_ProductoSoloEnUnaSede_CompletaCeroEnLasOtrasTresSedes()
        {
            // Arrange
            var servicio = new CatalogoGlobalService(SedesConviTec());
            Producto agua = CrearProducto("P050", "Agua Botella", "Bebidas", 750m);

            // Act
            servicio.ActualizarDisponibilidadSede("SEDE-LM", agua, 9, 1);
            ResumenCatalogoGlobalDto[] catalogo = servicio.ObtenerCatalogoGlobal();

            // Assert
            Assert.Single(catalogo);
            ResumenCatalogoGlobalDto item = catalogo[0];
            Assert.Equal(9, item.TotalUnidadesDisponibles);
            Assert.Equal(1, item.TotalUnidadesReservadas);

            Assert.Equal(0, item.DisponibilidadPorSede[0].UnidadesDisponibles); // SEDE-SJ
            Assert.Equal(0, item.DisponibilidadPorSede[1].UnidadesDisponibles); // SEDE-AL
            Assert.Equal(9, item.DisponibilidadPorSede[2].UnidadesDisponibles); // SEDE-LM
            Assert.Equal(1, item.DisponibilidadPorSede[2].UnidadesReservadas);
            Assert.Equal(0, item.DisponibilidadPorSede[3].UnidadesDisponibles); // SEDE-GU
        }

        [Fact]
        public void Extremo_ActualizacionDeSedeYDatosProducto_RefrescaSinDuplicarEntradas()
        {
            // Arrange
            var servicio = new CatalogoGlobalService(SedesConviTec());
            Producto inicial = CrearProducto("P003", "Pan Blanco", "Panadería", 1000m);
            Producto actualizado = CrearProducto("P003", "Pan Integral", "Panadería", 1250m);

            servicio.ActualizarDisponibilidadSede("SEDE-SJ", inicial, 10, 0);
            servicio.ActualizarDisponibilidadSede("SEDE-AL", inicial, 7, 2);

            // Act: se actualiza el stock y los datos del producto en SEDE-SJ
            servicio.ActualizarDisponibilidadSede("  sede-sj ", actualizado, 4, 1);
            ResumenCatalogoGlobalDto[] catalogo = servicio.ObtenerCatalogoGlobal();

            // Assert
            Assert.Single(catalogo);
            ResumenCatalogoGlobalDto dto = catalogo[0];
            Assert.Equal("Pan Integral", dto.NombreProducto);
            Assert.Equal(1250m, dto.Precio);
            Assert.Equal(11, dto.TotalUnidadesDisponibles); // 4 + 7
            Assert.Equal(3, dto.TotalUnidadesReservadas);    // 1 + 2
            Assert.Equal(4, dto.DisponibilidadPorSede[0].UnidadesDisponibles);
        }

        [Fact]
        public void Extremo_SedeDesconocidaOInventarioDeSedeNoRegistrada_ManejaSinCorromperEstado()
        {
            // Arrange
            var servicio = new CatalogoGlobalService(SedesConviTec());
            Producto cafe = CrearProducto("P001", "Café", "Bebidas", 3000m);

            var inventarioNoRegistrado = new InventarioLocal("SEDE-NO-EXISTE");
            inventarioNoRegistrado.EstablecerItem(new ItemInventarioSede("SEDE-NO-EXISTE", cafe, 10));

            // Act & Assert
            bool resultadoSedeDesconocida = servicio.ActualizarDisponibilidadSede("SEDE-X", cafe, 5);
            Assert.False(resultadoSedeDesconocida);
            Assert.Empty(servicio.ObtenerCatalogoGlobal());

            Assert.Throws<InvalidOperationException>(() =>
                servicio.SincronizarDesdeInventarioLocal(inventarioNoRegistrado));
        }

        [Fact]
        public void Extremo_ConfiguracionSedesInvalida_LanzaExcepcion()
        {
            Assert.Throws<ArgumentException>(() =>
                new CatalogoGlobalService(new[] { "SEDE-1", "SEDE-2", "SEDE-3" }));

            Assert.Throws<ArgumentException>(() =>
                new CatalogoGlobalService(new[] { "SEDE-1", " sede-1 ", "SEDE-3", "SEDE-4" }));

            Assert.Throws<ArgumentNullException>(() =>
                new CatalogoGlobalService(null!));
        }
    }
}