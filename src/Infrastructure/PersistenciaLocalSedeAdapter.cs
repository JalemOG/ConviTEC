using System;
using Core;

namespace Infrastructure
{
    public sealed class PersistenciaLocalSedeAdapter
    {
        private readonly ReconstructorSedeService _reconstructor;

        public PersistenciaLocalSedeAdapter(ReconstructorSedeService? reconstructor = null)
        {
            _reconstructor = reconstructor ?? new ReconstructorSedeService();
        }

        public EstadoSedeReconstruido CargarYReconstruirSede(string directorioSede, string codigoSede)
        {
            DatosSedeLocalDto datosDto = PersistenciaLocalTxtLoader.CargarDatosSede(directorioSede, codigoSede);
            return ReconstruirDesdeDto(datosDto);
        }

        public EstadoSedeReconstruido ReconstruirDesdeDto(DatosSedeLocalDto? datosDto)
        {
            if (datosDto == null)
                throw new ArgumentNullException(nameof(datosDto));

            DatosReconstruccionInventarioItem[] inventario = MapearInventario(datosDto.Inventario);
            DatosReconstruccionPedido[] pedidos = MapearPedidos(datosDto.Pedidos);
            DatosReconstruccionVenta[] ventas = MapearVentas(datosDto.Ventas);

            return _reconstructor.Reconstruir(
                codigoSede: datosDto.CodigoSede,
                inventarioDatos: inventario,
                pedidosDatos: pedidos,
                ventasDatos: ventas);
        }

        private static DatosReconstruccionInventarioItem[] MapearInventario(ItemInventarioLocalDto[]? origen)
        {
            if (origen == null || origen.Length == 0)
                return Array.Empty<DatosReconstruccionInventarioItem>();

            var destino = new DatosReconstruccionInventarioItem[origen.Length];
            for (int i = 0; i < origen.Length; i++)
            {
                ItemInventarioLocalDto item = origen[i];
                destino[i] = new DatosReconstruccionInventarioItem(
                    codigoProducto: item.CodigoProducto,
                    nombre: item.Nombre,
                    descripcion: item.Descripcion,
                    categoria: item.Categoria,
                    precio: item.Precio,
                    cantidadDisponible: item.CantidadDisponible,
                    cantidadReservada: item.CantidadReservada);
            }

            return destino;
        }

        private static DatosReconstruccionPedido[] MapearPedidos(PedidoLocalDto[]? origen)
        {
            if (origen == null || origen.Length == 0)
                return Array.Empty<DatosReconstruccionPedido>();

            var destino = new DatosReconstruccionPedido[origen.Length];
            for (int i = 0; i < origen.Length; i++)
            {
                PedidoLocalDto pedido = origen[i];
                destino[i] = new DatosReconstruccionPedido(
                    idPedido: pedido.IdPedido,
                    fechaCreacion: pedido.FechaCreacion,
                    codigoSedeOrigen: pedido.CodigoSedeOrigen,
                    destinoEntrega: pedido.DestinoEntrega,
                    estadoPedido: pedido.EstadoPedido,
                    minutosTraslado: pedido.MinutosTraslado,
                    sedesInvolucradas: pedido.SedesInvolucradas,
                    items: MapearLineas(pedido.Items));
            }

            return destino;
        }

        private static DatosReconstruccionVenta[] MapearVentas(VentaLocalDto[]? origen)
        {
            if (origen == null || origen.Length == 0)
                return Array.Empty<DatosReconstruccionVenta>();

            var destino = new DatosReconstruccionVenta[origen.Length];
            for (int i = 0; i < origen.Length; i++)
            {
                VentaLocalDto venta = origen[i];
                destino[i] = new DatosReconstruccionVenta(
                    idVenta: venta.IdVenta,
                    idPedido: venta.IdPedido,
                    fechaTransaccion: venta.FechaTransaccion,
                    codigoSede: venta.CodigoSede,
                    destinoEntrega: venta.DestinoEntrega,
                    minutosTraslado: venta.MinutosTraslado,
                    montoTotal: venta.MontoTotal,
                    items: MapearLineas(venta.Items));
            }

            return destino;
        }

        private static DatosReconstruccionLinea[] MapearLineas(LineaTransaccionLocalDto[]? origen)
        {
            if (origen == null || origen.Length == 0)
                return Array.Empty<DatosReconstruccionLinea>();

            var destino = new DatosReconstruccionLinea[origen.Length];
            for (int i = 0; i < origen.Length; i++)
            {
                LineaTransaccionLocalDto linea = origen[i];
                destino[i] = new DatosReconstruccionLinea(
                    codigoProducto: linea.CodigoProducto,
                    nombre: linea.Nombre,
                    descripcion: linea.Descripcion,
                    categoria: linea.Categoria,
                    cantidad: linea.Cantidad,
                    precioUnitario: linea.PrecioUnitario);
            }

            return destino;
        }
    }
}