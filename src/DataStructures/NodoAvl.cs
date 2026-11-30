using System;

namespace DataStructures
{
    public class NodoAvl<TKey, TValue> where TKey : IComparable<TKey>
    {
        public TKey Clave { get; set; }
        public TValue Valor { get; set; }
        public NodoAvl<TKey, TValue>? Izquierdo { get; set; }
        public NodoAvl<TKey, TValue>? Derecho { get; set; }
        public int Altura { get; set; }

        public NodoAvl(TKey clave, TValue valor)
        {
            Clave = clave ?? throw new ArgumentNullException(nameof(clave));
            Valor = valor;
            Izquierdo = null;
            Derecho = null;
            Altura = 1;
        }
    }
}