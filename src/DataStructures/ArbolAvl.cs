using System;

namespace DataStructures
{
    public class ArbolAvl<TKey, TValue> where TKey : IComparable<TKey>
    {
        private NodoAvl<TKey, TValue>? _raiz;
        private int _totalNodos;

        public int Cantidad => _totalNodos;

        public bool EstaVacio => _raiz == null;

        public void Insertar(TKey clave, TValue valor)
        {
            if (clave == null)
                throw new ArgumentNullException(nameof(clave));

            _raiz = InsertarRecursivo(_raiz, clave, valor);
        }

        public bool Buscar(TKey clave, out TValue? valor)
        {
            if (clave == null)
                throw new ArgumentNullException(nameof(clave));

            var actual = _raiz;
            while (actual != null)
            {
                int comparacion = clave.CompareTo(actual.Clave);
                if (comparacion < 0)
                {
                    actual = actual.Izquierdo;
                }
                else if (comparacion > 0)
                {
                    actual = actual.Derecho;
                }
                else
                {
                    valor = actual.Valor;
                    return true;
                }
            }

            valor = default;
            return false;
        }

        public bool Contiene(TKey clave) => Buscar(clave, out _);

        public TValue[] ObtenerEnOrden()
        {
            var resultado = new TValue[_totalNodos];
            int indice = 0;
            RecorrerInOrden(_raiz, resultado, ref indice);
            return resultado;
        }

        private NodoAvl<TKey, TValue> InsertarRecursivo(NodoAvl<TKey, TValue>? nodo, TKey clave, TValue valor)
        {
            if (nodo == null)
            {
                _totalNodos++;
                return new NodoAvl<TKey, TValue>(clave, valor);
            }

            int comparacion = clave.CompareTo(nodo.Clave);

            if (comparacion < 0)
            {
                nodo.Izquierdo = InsertarRecursivo(nodo.Izquierdo, clave, valor);
            }
            else if (comparacion > 0)
            {
                nodo.Derecho = InsertarRecursivo(nodo.Derecho, clave, valor);
            }
            else
            {
                // Clave existente: actualiza el valor sin duplicar nodos ni alterar el conteo
                nodo.Valor = valor;
                return nodo;
            }

            ActualizarAltura(nodo);
            return Balancear(nodo, clave);
        }

        private NodoAvl<TKey, TValue> Balancear(NodoAvl<TKey, TValue> nodo, TKey claveInsertada)
        {
            int balance = ObtenerBalance(nodo);

            // Caso Izquierda-Izquierda (LL): desbalance hacia la izquierda (> 1) y clave menor que hijo izquierdo
            if (balance > 1 && claveInsertada.CompareTo(nodo.Izquierdo!.Clave) < 0)
            {
                return RotarDerecha(nodo);
            }

            // Caso Derecha-Derecha (RR): desbalance hacia la derecha (< -1) y clave mayor que hijo derecho
            if (balance < -1 && claveInsertada.CompareTo(nodo.Derecho!.Clave) > 0)
            {
                return RotarIzquierda(nodo);
            }

            // Caso Izquierda-Derecha (LR): rotación simple izquierda en hijo izquierdo + rotación derecha en nodo
            if (balance > 1 && claveInsertada.CompareTo(nodo.Izquierdo!.Clave) > 0)
            {
                nodo.Izquierdo = RotarIzquierda(nodo.Izquierdo);
                return RotarDerecha(nodo);
            }

            // Caso Derecha-Izquierda (RL): rotación simple derecha en hijo derecho + rotación izquierda en nodo
            if (balance < -1 && claveInsertada.CompareTo(nodo.Derecho!.Clave) < 0)
            {
                nodo.Derecho = RotarDerecha(nodo.Derecho);
                return RotarIzquierda(nodo);
            }

            return nodo;
        }

        private NodoAvl<TKey, TValue> RotarDerecha(NodoAvl<TKey, TValue> y)
        {
            var x = y.Izquierdo!;
            var t2 = x.Derecho;

            x.Derecho = y;
            y.Izquierdo = t2;

            ActualizarAltura(y);
            ActualizarAltura(x);

            return x;
        }

        private NodoAvl<TKey, TValue> RotarIzquierda(NodoAvl<TKey, TValue> x)
        {
            var y = x.Derecho!;
            var t2 = y.Izquierdo;

            y.Izquierdo = x;
            x.Derecho = t2;

            ActualizarAltura(x);
            ActualizarAltura(y);

            return y;
        }

        private static int ObtenerAltura(NodoAvl<TKey, TValue>? nodo) => nodo?.Altura ?? 0;

        private static int ObtenerBalance(NodoAvl<TKey, TValue> nodo) =>
            ObtenerAltura(nodo.Izquierdo) - ObtenerAltura(nodo.Derecho);

        private static void ActualizarAltura(NodoAvl<TKey, TValue> nodo) =>
            nodo.Altura = 1 + Math.Max(ObtenerAltura(nodo.Izquierdo), ObtenerAltura(nodo.Derecho));

        private static void RecorrerInOrden(NodoAvl<TKey, TValue>? nodo, TValue[] destino, ref int indice)
        {
            if (nodo == null)
                return;

            RecorrerInOrden(nodo.Izquierdo, destino, ref indice);
            destino[indice++] = nodo.Valor;
            RecorrerInOrden(nodo.Derecho, destino, ref indice);
        }
    }
}