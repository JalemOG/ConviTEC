using System;

namespace Infrastructure
{
    public sealed class ItemInventarioLocalDto
    {
        public string CodigoProducto { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public decimal Precio { get; set; }
        public int CantidadDisponible { get; set; }
        public int CantidadReservada { get; set; }
    }

    public sealed class LineaTransaccionLocalDto
    {
        public string CodigoProducto { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
    }

    public sealed class PedidoLocalDto
    {
        public string IdPedido { get; set; } = string.Empty;
        public DateTime FechaCreacion { get; set; }
        public string CodigoSedeOrigen { get; set; } = string.Empty;
        public string DestinoEntrega { get; set; } = string.Empty;
        public string EstadoPedido { get; set; } = string.Empty;
        public int? MinutosTraslado { get; set; }
        public string[] SedesInvolucradas { get; set; } = Array.Empty<string>();
        public LineaTransaccionLocalDto[] Items { get; set; } = Array.Empty<LineaTransaccionLocalDto>();
    }

    public sealed class VentaLocalDto
    {
        public string IdVenta { get; set; } = string.Empty;
        public string IdPedido { get; set; } = string.Empty;
        public DateTime FechaTransaccion { get; set; }
        public string CodigoSede { get; set; } = string.Empty;
        public string DestinoEntrega { get; set; } = string.Empty;
        public int MinutosTraslado { get; set; }
        public decimal MontoTotal { get; set; }
        public LineaTransaccionLocalDto[] Items { get; set; } = Array.Empty<LineaTransaccionLocalDto>();
    }

    public sealed class DatosSedeLocalDto
    {
        public string CodigoSede { get; set; } = string.Empty;
        public ItemInventarioLocalDto[] Inventario { get; set; } = Array.Empty<ItemInventarioLocalDto>();
        public PedidoLocalDto[] Pedidos { get; set; } = Array.Empty<PedidoLocalDto>();
        public VentaLocalDto[] Ventas { get; set; } = Array.Empty<VentaLocalDto>();
    }
}