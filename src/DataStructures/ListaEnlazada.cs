using System;

namespace DataStructures
{
    public class ListaEnlazada<T>
    {
        private Nodo<T>? _cabeza;
        private Nodo<T>? _cola;
        private int _cantidad;

        public int Cantidad => _cantidad;
        public bool EstaVacia => _cantidad == 0;

        public void AgregarAlFinal(T valor)
        {
            var nuevoNodo = new Nodo<T>(valor);

            if (_cabeza == null)
            {
                _cabeza = nuevoNodo;
                _cola = nuevoNodo;
            }
            else
            {
                nuevoNodo.Previous = _cola;
                _cola!.Next = nuevoNodo;
                _cola = nuevoNodo;
            }

            _cantidad++;
        }

        public void AgregarAlInicio(T valor)
        {
            var nuevoNodo = new Nodo<T>(valor);

            if (_cabeza == null)
            {
                _cabeza = nuevoNodo;
                _cola = nuevoNodo;
            }
            else
            {
                nuevoNodo.Next = _cabeza;
                _cabeza.Previous = nuevoNodo;
                _cabeza = nuevoNodo;
            }

            _cantidad++;
        }

        public T ObtenerPrimero()
        {
            if (_cabeza == null)
                throw new InvalidOperationException("La lista enlazada está vacía.");

            return _cabeza.Value;
        }

        public T ObtenerUltimo()
        {
            if (_cola == null)
                throw new InvalidOperationException("La lista enlazada está vacía.");

            return _cola.Value;
        }

        public T RemoverPrimero()
        {
            if (_cabeza == null)
                throw new InvalidOperationException("No se puede remover de una lista enlazada vacía.");

            T valor = _cabeza.Value;
            DesenlazarNodo(_cabeza);
            return valor;
        }

        public T RemoverUltimo()
        {
            if (_cola == null)
                throw new InvalidOperationException("No se puede remover de una lista enlazada vacía.");

            T valor = _cola.Value;
            DesenlazarNodo(_cola);
            return valor;
        }

        /// <summary>
        /// Busca y remueve el primer elemento que cumpla con la condición especificada.
        /// Útil para despachar o cancelar un pedido puntual por su identificador.
        /// </summary>
        public bool RemoverDonde(Predicate<T> criterio, out T? valorRemovido)
        {
            if (criterio == null)
                throw new ArgumentNullException(nameof(criterio));

            var actual = _cabeza;
            while (actual != null)
            {
                if (criterio(actual.Value))
                {
                    valorRemovido = actual.Value;
                    DesenlazarNodo(actual);
                    return true;
                }
                actual = actual.Next;
            }

            valorRemovido = default;
            return false;
        }

        /// <summary>
        /// Busca el primer elemento que cumpla con la condición especificada sin removerlo.
        /// </summary>
        public bool BuscarDonde(Predicate<T> criterio, out T? valorEncontrado)
        {
            if (criterio == null)
                throw new ArgumentNullException(nameof(criterio));

            var actual = _cabeza;
            while (actual != null)
            {
                if (criterio(actual.Value))
                {
                    valorEncontrado = actual.Value;
                    return true;
                }
                actual = actual.Next;
            }

            valorEncontrado = default;
            return false;
        }

        /// <summary>
        /// Exporta los elementos en orden desde la cabeza hasta la cola usando un arreglo nativo.
        /// </summary>
        public T[] ToArray()
        {
            var resultado = new T[_cantidad];
            var actual = _cabeza;
            int indice = 0;

            while (actual != null)
            {
                resultado[indice++] = actual.Value;
                actual = actual.Next;
            }

            return resultado;
        }

        public void Limpiar()
        {
            var actual = _cabeza;
            while (actual != null)
            {
                var siguiente = actual.Next;
                actual.Next = null;
                actual.Previous = null;
                actual = siguiente;
            }

            _cabeza = null;
            _cola = null;
            _cantidad = 0;
        }

        private void DesenlazarNodo(Nodo<T> nodo)
        {
            if (nodo.Previous != null)
            {
                nodo.Previous.Next = nodo.Next;
            }
            else
            {
                // El nodo a eliminar es la cabeza
                _cabeza = nodo.Next;
            }

            if (nodo.Next != null)
            {
                nodo.Next.Previous = nodo.Previous;
            }
            else
            {
                // El nodo a eliminar es la cola
                _cola = nodo.Previous;
            }

            nodo.Next = null;
            nodo.Previous = null;
            _cantidad--;
        }
    }
}