using System;
using DataStructures;

namespace Core
{
    public sealed class EstadoSedeReconstruido
    {
        public string CodigoSede { get; }
        public InventarioLocal InventarioLocal { get; }
        public ListaEnlazada<Pedido> HistorialPedidos { get; }
        public ListaEnlazada<Pedido> PedidosPendientes { get; }
        public ListaEnlazada<VentaRegistrada> Ventas { get; }

        public EstadoSedeReconstruido(
            string codigoSede,
            InventarioLocal inventarioLocal,
            ListaEnlazada<Pedido> historialPedidos,
            ListaEnlazada<Pedido> pedidosPendientes,
            ListaEnlazada<VentaRegistrada> ventas)
        {
            CodigoSede = codigoSede ?? throw new ArgumentNullException(nameof(codigoSede));
            InventarioLocal = inventarioLocal ?? throw new ArgumentNullException(nameof(inventarioLocal));
            HistorialPedidos = historialPedidos ?? throw new ArgumentNullException(nameof(historialPedidos));
            PedidosPendientes = pedidosPendientes ?? throw new ArgumentNullException(nameof(pedidosPendientes));
            Ventas = ventas ?? throw new ArgumentNullException(nameof(ventas));
        }
    }
}