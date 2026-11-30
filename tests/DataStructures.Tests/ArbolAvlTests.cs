using System;
using DataStructures;
using Xunit;

namespace DataStructures.Tests
{
    public class ArbolAvlTests
    {
        // =========================================================
        // 1. NODO AVL: CASOS COMUNES Y EXTREMOS
        // =========================================================

        [Fact]
        public void Comun_NodoAvlConstructor_InicializaPropiedadesYAlturaUno()
        {
            var nodo = new NodoAvl<string, int>("P001", 25);

            Assert.Equal("P001", nodo.Clave);
            Assert.Equal(25, nodo.Valor);
            Assert.Null(nodo.Izquierdo);
            Assert.Null(nodo.Derecho);
            Assert.Equal(1, nodo.Altura);
        }

        [Fact]
        public void Extremo_NodoAvlClaveNula_LanzaArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new NodoAvl<string, int>(null!, 10));
        }

        // =========================================================
        // 2. ARBOL AVL: CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_InsertarYBuscar_EncuentraClavesExistentesYRetornaOrdenadoInOrden()
        {
            var arbol = new ArbolAvl<string, string>();
            arbol.Insertar("P010", "Arroz");
            arbol.Insertar("P002", "Café");
            arbol.Insertar("P025", "Azúcar");
            arbol.Insertar("P007", "Leche");

            Assert.Equal(4, arbol.Cantidad);
            Assert.False(arbol.EstaVacio);
            Assert.True(arbol.Buscar("P007", out string? valor));
            Assert.Equal("Leche", valor);
            Assert.True(arbol.Contiene("P025"));

            string[] ordenados = arbol.ObtenerEnOrden();
            Assert.Equal(new[] { "Café", "Leche", "Arroz", "Azúcar" }, ordenados);
        }

        [Fact]
        public void Comun_InsercionesOrdenadasYEnReversa_MantienenOrdenInOrdenYBalance()
        {
            var arbolAsc = new ArbolAvl<int, string>();
            for (int i = 1; i <= 7; i++)
                arbolAsc.Insertar(i, $"Item-{i}");

            Assert.Equal(7, arbolAsc.Cantidad);
            Assert.Equal(
                new[] { "Item-1", "Item-2", "Item-3", "Item-4", "Item-5", "Item-6", "Item-7" },
                arbolAsc.ObtenerEnOrden());

            var arbolDesc = new ArbolAvl<int, string>();
            for (int i = 7; i >= 1; i--)
                arbolDesc.Insertar(i, $"Item-{i}");

            Assert.Equal(7, arbolDesc.Cantidad);
            Assert.Equal(
                new[] { "Item-1", "Item-2", "Item-3", "Item-4", "Item-5", "Item-6", "Item-7" },
                arbolDesc.ObtenerEnOrden());
        }

        // =========================================================
        // 3. ARBOL AVL: CASOS EXTREMOS Y ROTACIONES
        // =========================================================

        [Fact]
        public void Extremo_ArbolVacio_RetornaArregloVacioYNoEncuentraClaves()
        {
            var arbol = new ArbolAvl<string, int>();

            Assert.True(arbol.EstaVacio);
            Assert.Equal(0, arbol.Cantidad);
            Assert.False(arbol.Contiene("P001"));
            Assert.False(arbol.Buscar("P001", out int valor));
            Assert.Equal(0, valor);
            Assert.Empty(arbol.ObtenerEnOrden());
        }

        [Fact]
        public void Extremo_RotacionSimpleIzquierdaIzquierda_RebalanceaYConservaOrden()
        {
            // Inserción descendente (30, 20, 10) fuerza rotación simple a la derecha (LL)
            var arbol = new ArbolAvl<int, string>();
            arbol.Insertar(30, "Treinta");
            arbol.Insertar(20, "Veinte");
            arbol.Insertar(10, "Diez");

            Assert.Equal(3, arbol.Cantidad);
            Assert.Equal(new[] { "Diez", "Veinte", "Treinta" }, arbol.ObtenerEnOrden());
            Assert.True(arbol.Contiene(10));
            Assert.True(arbol.Contiene(20));
            Assert.True(arbol.Contiene(30));
        }

        [Fact]
        public void Extremo_RotacionSimpleDerechaDerecha_RebalanceaYConservaOrden()
        {
            // Inserción ascendente (10, 20, 30) fuerza rotación simple a la izquierda (RR)
            var arbol = new ArbolAvl<int, string>();
            arbol.Insertar(10, "Diez");
            arbol.Insertar(20, "Veinte");
            arbol.Insertar(30, "Treinta");

            Assert.Equal(3, arbol.Cantidad);
            Assert.Equal(new[] { "Diez", "Veinte", "Treinta" }, arbol.ObtenerEnOrden());
        }

        [Fact]
        public void Extremo_RotacionDobleIzquierdaDerecha_RebalanceaYConservaOrden()
        {
            // Inserción (30, 10, 20) fuerza rotación doble izquierda-derecha (LR)
            var arbol = new ArbolAvl<int, string>();
            arbol.Insertar(30, "Treinta");
            arbol.Insertar(10, "Diez");
            arbol.Insertar(20, "Veinte");

            Assert.Equal(3, arbol.Cantidad);
            Assert.Equal(new[] { "Diez", "Veinte", "Treinta" }, arbol.ObtenerEnOrden());
        }

        [Fact]
        public void Extremo_RotacionDobleDerechaIzquierda_RebalanceaYConservaOrden()
        {
            // Inserción (10, 30, 20) fuerza rotación doble derecha-izquierda (RL)
            var arbol = new ArbolAvl<int, string>();
            arbol.Insertar(10, "Diez");
            arbol.Insertar(30, "Treinta");
            arbol.Insertar(20, "Veinte");

            Assert.Equal(3, arbol.Cantidad);
            Assert.Equal(new[] { "Diez", "Veinte", "Treinta" }, arbol.ObtenerEnOrden());
        }

        [Fact]
        public void Extremo_InsertarClaveExistente_ActualizaValorSinDuplicarCantidad()
        {
            var arbol = new ArbolAvl<string, int>();
            arbol.Insertar("P001", 10);
            arbol.Insertar("P002", 20);
            arbol.Insertar("P001", 99);

            Assert.Equal(2, arbol.Cantidad);
            Assert.True(arbol.Buscar("P001", out int cantidad));
            Assert.Equal(99, cantidad);
            Assert.Equal(new[] { 99, 20 }, arbol.ObtenerEnOrden());
        }

        [Fact]
        public void Extremo_ClaveNulaEnInsertarOBuscar_LanzaArgumentNullException()
        {
            var arbol = new ArbolAvl<string, int>();

            Assert.Throws<ArgumentNullException>(() => arbol.Insertar(null!, 1));
            Assert.Throws<ArgumentNullException>(() => arbol.Buscar(null!, out _));
        }

        [Fact]
        public void Extremo_BuscarClaveInexistente_RetornaFalseYDefault()
        {
            var arbol = new ArbolAvl<string, string>();
            arbol.Insertar("P001", "Café");
            arbol.Insertar("P003", "Té");

            bool encontrado = arbol.Buscar("P002", out string? valor);

            Assert.False(encontrado);
            Assert.Null(valor);
            Assert.False(arbol.Contiene("P099"));
        }
    }
}