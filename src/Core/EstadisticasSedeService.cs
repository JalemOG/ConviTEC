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

        public ResultadoRendimientoPedido CalcularRendimientoPedido(Pedido pedido)
        {
            if (pedido == null)
                throw new ArgumentNullException(nameof(pedido));

            if (pedido.Estado != EstadoPedido.Entregado)
                throw new InvalidOperationException(
                    $"Solo se puede calcular el rendimiento de pedidos entregados. Estado actual: {pedido.Estado}.");

            if (!pedido.MinutosTraslado.HasValue)
                throw new InvalidOperationException(
                    $"El pedido '{pedido.Id}' está marcado como entregado pero no tiene minutos de traslado registrados.");

            int minutos = pedido.MinutosTraslado.Value;
            if (minutos < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(pedido),
                    "Los minutos de traslado no pueden ser negativos.");

            decimal montoTotal = pedido.MontoTotal;
            decimal rendimiento = minutos == 0 ? 0m : montoTotal / minutos;

            return new ResultadoRendimientoPedido(
                idPedido: pedido.Id,
                fechaCreacion: pedido.FechaCreacion,
                destinoEntrega: pedido.DestinoEntrega,
                montoTotalVenta: montoTotal,
                minutosTraslado: minutos,
                rendimiento: rendimiento);
        }

        public ResultadoRendimientoPedido[] CalcularRendimientoPedidosEntregados(ListaEnlazada<Pedido> pedidos)
        {
            if (pedidos == null)
                throw new ArgumentNullException(nameof(pedidos));

            return CalcularRendimientoPedidosEntregados(pedidos.ToArray());
        }

        public ResultadoRendimientoPedido[] CalcularRendimientoPedidosEntregados(Pedido[]? pedidos)
        {
            if (pedidos == null || pedidos.Length == 0)
                return Array.Empty<ResultadoRendimientoPedido>();

            int cantidadEntregados = 0;
            for (int i = 0; i < pedidos.Length; i++)
            {
                Pedido? actual = pedidos[i];
                if (actual != null && actual.Estado == EstadoPedido.Entregado)
                {
                    cantidadEntregados++;
                }
            }

            if (cantidadEntregados == 0)
                return Array.Empty<ResultadoRendimientoPedido>();

            var resultados = new ResultadoRendimientoPedido[cantidadEntregados];
            int indice = 0;

            for (int i = 0; i < pedidos.Length; i++)
            {
                Pedido? actual = pedidos[i];
                if (actual == null || actual.Estado != EstadoPedido.Entregado)
                    continue;

                resultados[indice] = CalcularRendimientoPedido(actual);
                indice++;
            }

            return resultados;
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

        public ResultadoRendimientoPedido[] ObtenerPeoresPedidos(
            ListaEnlazada<Pedido> pedidos,
            int? limite = null)
        {
            ResultadoRendimientoPedido[] rendimientos = CalcularRendimientoPedidosEntregados(pedidos);
            var selector = new ObtenerPeoresPedidos();
            return selector.Ejecutar(rendimientos, limite);
        }
    }


}