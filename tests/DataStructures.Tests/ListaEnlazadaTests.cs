using System;
using DataStructures;
using Xunit;

namespace DataStructures.Tests
{
    public class ListaEnlazadaTests
    {
        // =========================================================
        // 1. NODO<T>: CASOS COMUNES Y EXTREMOS
        // =========================================================

        [Fact]
        public void Comun_NodoConstructor_InicializaValorYReferenciasEnNulo()
        {
            var nodo = new Nodo<string>("PED-001");

            Assert.Equal("PED-001", nodo.Value);
            Assert.Null(nodo.Next);
            Assert.Null(nodo.Previous);
        }

        [Fact]
        public void Extremo_NodoDobleEnlace_PermiteConectarYDesconectarSinFugas()
        {
            var primero = new Nodo<int>(10);
            var segundo = new Nodo<int>(20);

            primero.Next = segundo;
            segundo.Previous = primero;

            Assert.Same(segundo, primero.Next);
            Assert.Same(primero, segundo.Previous);
            Assert.Null(primero.Previous);
            Assert.Null(segundo.Next);
        }

        // =========================================================
        // 2. LISTA ENLAZADA: CASOS COMUNES
        // =========================================================

        [Fact]
        public void Comun_AgregarAlFinalYToArray_ConservaOrdenDeInsercion()
        {
            var lista = new ListaEnlazada<string>();
            lista.AgregarAlFinal("PED-01");
            lista.AgregarAlFinal("PED-02");
            lista.AgregarAlFinal("PED-03");

            Assert.Equal(3, lista.Cantidad);
            Assert.False(lista.EstaVacia);
            Assert.Equal("PED-01", lista.ObtenerPrimero());
            Assert.Equal("PED-03", lista.ObtenerUltimo());
            Assert.Equal(new[] { "PED-01", "PED-02", "PED-03" }, lista.ToArray());
        }

        [Fact]
        public void Comun_AgregarAlInicio_InsertaAlFrenteCorrectamente()
        {
            var lista = new ListaEnlazada<int>();
            lista.AgregarAlInicio(30);
            lista.AgregarAlInicio(20);
            lista.AgregarAlInicio(10);

            Assert.Equal(3, lista.Cantidad);
            Assert.Equal(10, lista.ObtenerPrimero());
            Assert.Equal(30, lista.ObtenerUltimo());
            Assert.Equal(new[] { 10, 20, 30 }, lista.ToArray());
        }

        [Fact]
        public void Comun_RemoverPrimeroYUltimo_ActualizaExtremosYCantidad()
        {
            var lista = new ListaEnlazada<string>();
            lista.AgregarAlFinal("PED-1");
            lista.AgregarAlFinal("PED-2");
            lista.AgregarAlFinal("PED-3");
            lista.AgregarAlFinal("PED-4");

            string primeroRemovido = lista.RemoverPrimero();
            string ultimoRemovido = lista.RemoverUltimo();

            Assert.Equal("PED-1", primeroRemovido);
            Assert.Equal("PED-4", ultimoRemovido);
            Assert.Equal(2, lista.Cantidad);
            Assert.Equal(new[] { "PED-2", "PED-3" }, lista.ToArray());
        }

        [Fact]
        public void Comun_BuscarYRemoverDonde_EncuentraYExtraeElementoIntermedio()
        {
            var lista = new ListaEnlazada<string>();
            lista.AgregarAlFinal("PED-A");
            lista.AgregarAlFinal("PED-B");
            lista.AgregarAlFinal("PED-C");

            bool encontrado = lista.BuscarDonde(x => x == "PED-B", out string? hallado);
            bool removido = lista.RemoverDonde(x => x == "PED-B", out string? extraido);

            Assert.True(encontrado);
            Assert.Equal("PED-B", hallado);
            Assert.True(removido);
            Assert.Equal("PED-B", extraido);
            Assert.Equal(2, lista.Cantidad);
            Assert.Equal(new[] { "PED-A", "PED-C" }, lista.ToArray());
        }

        // =========================================================
        // 3. LISTA ENLAZADA: CASOS EXTREMOS
        // =========================================================

        [Fact]
        public void Extremo_ListaVacia_RetornaArregloVacioYLanzaEnAccesosORemociones()
        {
            var lista = new ListaEnlazada<int>();

            Assert.True(lista.EstaVacia);
            Assert.Equal(0, lista.Cantidad);
            Assert.Empty(lista.ToArray());

            Assert.Throws<InvalidOperationException>(() => lista.ObtenerPrimero());
            Assert.Throws<InvalidOperationException>(() => lista.ObtenerUltimo());
            Assert.Throws<InvalidOperationException>(() => lista.RemoverPrimero());
            Assert.Throws<InvalidOperationException>(() => lista.RemoverUltimo());
        }

        [Fact]
        public void Extremo_UnSoloElemento_AlRemoverDejaListaVaciaYReutilizable()
        {
            var lista = new ListaEnlazada<string>();
            lista.AgregarAlFinal("UNICO");

            string extraido = lista.RemoverPrimero();

            Assert.Equal("UNICO", extraido);
            Assert.True(lista.EstaVacia);
            Assert.Equal(0, lista.Cantidad);
            Assert.Empty(lista.ToArray());

            // Verificar que sigue funcionando tras quedar vacía desde 1 elemento
            lista.AgregarAlInicio("NUEVO");
            Assert.False(lista.EstaVacia);
            Assert.Equal(1, lista.Cantidad);
            Assert.Equal("NUEVO", lista.ObtenerPrimero());
            Assert.Equal("NUEVO", lista.ObtenerUltimo());
        }

        [Fact]
        public void Extremo_RemoverCabezaYColaMedianteCriterio_AjustaReferenciasSinErrores()
        {
            var lista = new ListaEnlazada<int>();
            lista.AgregarAlFinal(100);
            lista.AgregarAlFinal(200);
            lista.AgregarAlFinal(300);

            Assert.True(lista.RemoverDonde(x => x == 100, out int remCabeza));
            Assert.Equal(100, remCabeza);
            Assert.Equal(200, lista.ObtenerPrimero());

            Assert.True(lista.RemoverDonde(x => x == 300, out int remCola));
            Assert.Equal(300, remCola);
            Assert.Equal(200, lista.ObtenerUltimo());

            Assert.Equal(1, lista.Cantidad);
            Assert.Equal(new[] { 200 }, lista.ToArray());
        }

        [Fact]
        public void Extremo_CriterioNoCoincidente_RetornaFalseYDefaultSinModificarLista()
        {
            var lista = new ListaEnlazada<string>();
            lista.AgregarAlFinal("PED-10");
            lista.AgregarAlFinal("PED-20");

            bool encontrado = lista.BuscarDonde(x => x == "INEXISTENTE", out string? noEncontrado);
            bool removido = lista.RemoverDonde(x => x == "INEXISTENTE", out string? noRemovido);

            Assert.False(encontrado);
            Assert.Null(noEncontrado);
            Assert.False(removido);
            Assert.Null(noRemovido);
            Assert.Equal(2, lista.Cantidad);
            Assert.Equal(new[] { "PED-10", "PED-20" }, lista.ToArray());
        }

        [Fact]
        public void Extremo_PredicadoNulo_LanzaArgumentNullException()
        {
            var lista = new ListaEnlazada<int>();
            lista.AgregarAlFinal(1);

            Assert.Throws<ArgumentNullException>(() => lista.BuscarDonde(null!, out _));
            Assert.Throws<ArgumentNullException>(() => lista.RemoverDonde(null!, out _));
        }

        [Fact]
        public void Extremo_LimpiarLista_RestableceEstadoYPermiteReinsertar()
        {
            var lista = new ListaEnlazada<int>();
            for (int i = 1; i <= 5; i++)
                lista.AgregarAlFinal(i * 10);

            lista.Limpiar();

            Assert.True(lista.EstaVacia);
            Assert.Equal(0, lista.Cantidad);
            Assert.Empty(lista.ToArray());

            lista.AgregarAlFinal(999);
            Assert.Equal(1, lista.Cantidad);
            Assert.Equal(999, lista.ObtenerPrimero());
            Assert.Equal(999, lista.ObtenerUltimo());
        }
    }
}