namespace DataStructures
{
    public class Nodo<T>
    {
        public T Value { get; set; }
        public Nodo<T>? Next { get; set; }
        public Nodo<T>? Previous { get; set; }

        public Nodo(T value)
        {
            Value = value;
            Next = null;
            Previous = null;
        }
    }
}