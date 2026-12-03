using System;
using DataStructures;

namespace Core
{
    public sealed class EstadisticasSedeService
    {
        private sealed class AcumuladorProducto
        {
            public string CodigoProducto { get; }
            public string NombreProducto { get; }
            public string Categoria { get; }
            public int UnidadesVendidas { get; private set; }
            public decimal IngresoTotal { get; private set; }

            public AcumuladorProducto(string codigoProducto, string nombreProducto, string categoria)
            {
                CodigoProducto = codigoProducto;
                NombreProducto = nombreProducto;
                Categoria = categoria;
                UnidadesVendidas = 0;
                IngresoTotal = 0m;
            }

            public void AcumularVenta(int cantidad, decimal precioUnitario)
            {
                UnidadesVendidas += cantidad;
                IngresoTotal += cantidad * precioUnitario;
            }
        }

        public string CodigoSede { get; }

        public EstadisticasSedeService(string codigoSede)
        {
            if (string.IsNullOrWhiteSpace(codigoSede))
                throw new ArgumentException("El código de la sede es obligatorio.", nameof(codigoSede));

            CodigoSede = codigoSede.Trim();
        }

        public ResultadoProductoEstrella ObtenerProductoEstrella(ListaEnlazada<Pedido> pedidos)
        {
            if (pedidos == null)
                throw new ArgumentNullException(nameof(pedidos));

            return ObtenerProductoEstrella(pedidos.ToArray());
        }

        public ResultadoProductoEstrella ObtenerProductoEstrella(Pedido[]? pedidos)
        {
            if (pedidos == null || pedidos.Length == 0)
                return ResultadoProductoEstrella.SinVentas("No hay pedidos registrados en la sede.");

            var acumuladores = new ArbolAvl<string, AcumuladorProducto>();
            bool huboPedidosEntregados = false;

            for (int i = 0; i < pedidos.Length; i++)
            {
                Pedido pedido = pedidos[i];
                if (pedido == null || pedido.Estado != EstadoPedido.Entregado)
                    continue;

                huboPedidosEntregados = true;
                ItemPedido[] items = pedido.Items;

                for (int j = 0; j < items.Length; j++)
                {
                    ItemPedido item = items[j];
                    string codigoNormalizado = item.Producto.Codigo.Trim().ToUpperInvariant();

                    if (!acumuladores.Buscar(codigoNormalizado, out AcumuladorProducto? acumulador) || acumulador == null)
                    {
                        acumulador = new AcumuladorProducto(
                            item.Producto.Codigo,
                            item.Producto.Nombre,
                            item.Producto.Categoria);
                        acumuladores.Insertar(codigoNormalizado, acumulador);
                    }

                    acumulador.AcumularVenta(item.Cantidad, item.PrecioUnitario);
                }
            }

            if (!huboPedidosEntregados)
                return ResultadoProductoEstrella.SinVentas("No hay pedidos entregados para calcular el Producto Estrella.");

            AcumuladorProducto[] candidatos = acumuladores.ObtenerEnOrden();
            if (candidatos.Length == 0)
                return ResultadoProductoEstrella.SinVentas("No hay productos vendidos en pedidos entregados.");

            AcumuladorProducto mejor = candidatos[0];
            for (int i = 1; i < candidatos.Length; i++)
            {
                AcumuladorProducto actual = candidatos[i];
                bool superaIngreso = actual.IngresoTotal > mejor.IngresoTotal;
                bool empataIngresoYSuperaUnidades =
                    actual.IngresoTotal == mejor.IngresoTotal &&
                    actual.UnidadesVendidas > mejor.UnidadesVendidas;

                if (superaIngreso || empataIngresoYSuperaUnidades)
                {
                    mejor = actual;
                }
            }

            return ResultadoProductoEstrella.Encontrado(
                codigoProducto: mejor.CodigoProducto,
                nombreProducto: mejor.NombreProducto,
                categoria: mejor.Categoria,
                unidadesVendidasTotales: mejor.UnidadesVendidas,
                ingresoTotalGenerado: mejor.IngresoTotal);
        }
    }
}