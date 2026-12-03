using System;
using Core;
using DataStructures;

namespace Infrastructure
{
    public sealed class PersistenciaLocalSedeWriterAdapter
    {
        private readonly string _directorioSede;

        public string DirectorioSede => _directorioSede;

        public PersistenciaLocalSedeWriterAdapter(string directorioSede)
        {
            if (string.IsNullOrWhiteSpace(directorioSede))
                throw new ArgumentException("El directorio de la sede es obligatorio.", nameof(directorioSede));

            _directorioSede = directorioSede.Trim();
        }

        public void GuardarInventario(InventarioLocal inventarioLocal)
        {
            if (inventarioLocal == null)
                throw new ArgumentNullException(nameof(inventarioLocal));

            ResumenInventarioLocal[] resumenes = inventarioLocal.ObtenerListadoInventario();
            var dtos = new ItemInventarioLocalDto[resumenes.Length];

            for (int i = 0; i < resumenes.Length; i++)
            {
                ResumenInventarioLocal r = resumenes[i];
                string codigoNormalizado = r.CodigoProducto.Trim().ToUpperInvariant();
                string descripcion = string.Empty;

                if (inventarioLocal.TryObtenerItem(codigoNormalizado, out ItemInventarioSede? itemReal) &&
                    itemReal != null)
                {
                    descripcion = itemReal.Producto.Descripcion;
                }

                dtos[i] = new ItemInventarioLocalDto
                {
                    CodigoProducto = r.CodigoProducto,
                    Nombre = r.NombreProducto,
                    Descripcion = descripcion,
                    Categoria = r.Categoria,
                    Precio = r.Precio,
                    CantidadDisponible = r.UnidadesDisponibles,
                    CantidadReservada = r.UnidadesReservadas
                };
            }

            string rutaArchivo = System.IO.Path.Combine(
                _directorioSede,
                PersistenciaLocalTxtLoader.NombreArchivoInventario);

            PersistenciaLocalTxtWriter.GuardarInventario(rutaArchivo, dtos);
        }

        public void GuardarPedidos(ListaEnlazada<Pedido>? pedidos)
        {
            Pedido[] arregloPedidos = pedidos != null ? pedidos.ToArray() : Array.Empty<Pedido>();
            var dtos = new PedidoLocalDto[arregloPedidos.Length];

            for (int i = 0; i < arregloPedidos.Length; i++)
            {
                Pedido pedido = arregloPedidos[i];
                dtos[i] = new PedidoLocalDto
                {
                    IdPedido = pedido.Id,
                    FechaCreacion = pedido.FechaCreacion,
                    CodigoSedeOrigen = pedido.CodigoSedeOrigen,
                    DestinoEntrega = pedido.DestinoEntrega,
                    EstadoPedido = pedido.Estado.ToString(),
                    MinutosTraslado = pedido.MinutosTraslado,
                    SedesInvolucradas = CopiarArregloStrings(pedido.SedesInvolucradas),
                    Items = MapearItemsPedido(pedido.Items)
                };
            }

            string rutaArchivo = System.IO.Path.Combine(
                _directorioSede,
                PersistenciaLocalTxtLoader.NombreArchivoPedidos);

            PersistenciaLocalTxtWriter.GuardarPedidos(rutaArchivo, dtos);
        }

        public void GuardarVentas(ListaEnlazada<VentaRegistrada>? ventas)
        {
            VentaRegistrada[] arregloVentas = ventas != null ? ventas.ToArray() : Array.Empty<VentaRegistrada>();
            var dtos = new VentaLocalDto[arregloVentas.Length];

            for (int i = 0; i < arregloVentas.Length; i++)
            {
                VentaRegistrada venta = arregloVentas[i];
                dtos[i] = new VentaLocalDto
                {
                    IdVenta = venta.IdVenta,
                    IdPedido = venta.IdPedido,
                    FechaTransaccion = venta.FechaTransaccion,
                    CodigoSede = venta.CodigoSede,
                    DestinoEntrega = venta.DestinoEntrega,
                    MinutosTraslado = venta.MinutosTraslado,
                    MontoTotal = venta.MontoTotal,
                    Items = MapearLineasVenta(venta.Items)
                };
            }

            string rutaArchivo = System.IO.Path.Combine(
                _directorioSede,
                PersistenciaLocalTxtLoader.NombreArchivoVentas);

            PersistenciaLocalTxtWriter.GuardarVentas(rutaArchivo, dtos);
        }
        
        public void GuardarTodo(
            InventarioLocal inventarioLocal,
            ListaEnlazada<Pedido>? pedidos,
            ListaEnlazada<VentaRegistrada>? ventas)
        {
            GuardarInventario(inventarioLocal);
            GuardarPedidos(pedidos);
            GuardarVentas(ventas);
        }

        private static string[] CopiarArregloStrings(string[]? origen)
        {
            if (origen == null || origen.Length == 0)
                return Array.Empty<string>();

            var copia = new string[origen.Length];
            Array.Copy(origen, copia, origen.Length);
            return copia;
        }

        private static LineaTransaccionLocalDto[] MapearItemsPedido(ItemPedido[] items)
        {
            var resultado = new LineaTransaccionLocalDto[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                ItemPedido item = items[i];
                resultado[i] = new LineaTransaccionLocalDto
                {
                    CodigoProducto = item.Producto.Codigo,
                    Nombre = item.Producto.Nombre,
                    Descripcion = item.Producto.Descripcion,
                    Categoria = item.Producto.Categoria,
                    Cantidad = item.Cantidad,
                    PrecioUnitario = item.PrecioUnitario
                };
            }
            return resultado;
        }

        private static LineaTransaccionLocalDto[] MapearLineasVenta(LineaVentaRegistrada[] items)
        {
            var resultado = new LineaTransaccionLocalDto[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                LineaVentaRegistrada linea = items[i];
                resultado[i] = new LineaTransaccionLocalDto
                {
                    CodigoProducto = linea.CodigoProducto,
                    Nombre = linea.NombreProducto,
                    Descripcion = linea.Descripcion,
                    Categoria = linea.Categoria,
                    Cantidad = linea.Cantidad,
                    PrecioUnitario = linea.PrecioUnitario
                };
            }
            return resultado;
        }
    }
}