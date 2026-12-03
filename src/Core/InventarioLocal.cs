using System;
using DataStructures;

namespace Core
{
    public class InventarioLocal
    {
        private readonly ArbolAvl<string, ItemInventarioSede> _arbolInventario;
        private readonly Action<InventarioLocal>? _onInventarioModificado;

        public string CodigoSede { get; }

        public InventarioLocal(string codigoSede)
        {
            if (string.IsNullOrWhiteSpace(codigoSede))
                throw new ArgumentException("El código de la sede es obligatorio.", nameof(codigoSede));

            CodigoSede = codigoSede.Trim();
            _arbolInventario = new ArbolAvl<string, ItemInventarioSede>();
            Action<InventarioLocal>? onInventarioModificado = null;
            _onInventarioModificado = onInventarioModificado;
        }

        public void EstablecerItem(ItemInventarioSede item)
        {
            if (item == null)
                throw new ArgumentNullException(nameof(item));

            string codigoNormalizado = item.Producto.Codigo.Trim();
            _arbolInventario.Insertar(codigoNormalizado, item);
            NotificarCambioInventario();
        }

        public ResumenInventarioLocal[] ObtenerListadoInventario()
        {
            ItemInventarioSede[] itemsOrdenados = _arbolInventario.ObtenerEnOrden();
            var listado = new ResumenInventarioLocal[itemsOrdenados.Length];

            for (int i = 0; i < itemsOrdenados.Length; i++)
            {
                ItemInventarioSede item = itemsOrdenados[i];
                listado[i] = new ResumenInventarioLocal(
                    codigoProducto: item.Producto.Codigo,
                    nombreProducto: item.Producto.Nombre,
                    categoria: item.Producto.Categoria,
                    precio: item.Producto.Precio,
                    unidadesDisponibles: item.CantidadDisponible,
                    unidadesReservadas: item.CantidadReservada
                );
            }

            return listado;
        }

        public bool TryObtenerItem(string codigoProducto, out ItemInventarioSede? item)
        {
            if (string.IsNullOrWhiteSpace(codigoProducto))
            {
                item = null;
                return false;
            }

            string codigoNormalizado = codigoProducto.Trim().ToUpperInvariant();
            return _arbolInventario.Buscar(codigoNormalizado, out item);
        }

        public ResultadoIncorporacionInventario IncorporarUnidades(string codigoProducto, int cantidad)
        {
            string codigoNormalizado = codigoProducto?.Trim().ToUpperInvariant() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(codigoNormalizado))
            {
                return ResultadoIncorporacionInventario.Fallido(
                    codigoProducto: codigoNormalizado,
                    unidadesIncorporadas: cantidad,
                    mensaje: "El código del producto es obligatorio.");
            }

            if (cantidad <= 0)
            {
                return ResultadoIncorporacionInventario.Fallido(
                    codigoProducto: codigoNormalizado,
                    unidadesIncorporadas: cantidad,
                    mensaje: "La cantidad a incorporar debe ser mayor que cero.");
            }

            if (!TryObtenerItem(codigoNormalizado, out ItemInventarioSede? item) || item == null)
            {
                return ResultadoIncorporacionInventario.Fallido(
                    codigoProducto: codigoNormalizado,
                    unidadesIncorporadas: cantidad,
                    mensaje: $"El producto con código '{codigoNormalizado}' no existe en el inventario local.");
            }

            item.AgregarStock(cantidad);

            NotificarCambioInventario();

            return ResultadoIncorporacionInventario.Correcto(
                codigoProducto: item.Producto.Codigo,
                unidadesIncorporadas: cantidad,
                cantidadDisponibleActual: item.CantidadDisponible);
        }

        public ResultadoDescuentoInventario DescontarUnidadesConfirmadas(string codigoProducto, int cantidad)
        {
            string codigoNormalizado = codigoProducto?.Trim().ToUpperInvariant() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(codigoNormalizado))
            {
                return ResultadoDescuentoInventario.Fallido(
                    codigoNormalizado,
                    cantidad,
                    "El código del producto es obligatorio.");
            }

            if (cantidad <= 0)
            {
                return ResultadoDescuentoInventario.Fallido(
                    codigoNormalizado,
                    cantidad,
                    "La cantidad a descontar debe ser mayor que cero.");
            }

            if (!TryObtenerItem(codigoNormalizado, out ItemInventarioSede? item) || item == null)
            {
                return ResultadoDescuentoInventario.Fallido(
                    codigoNormalizado,
                    cantidad,
                    $"El producto con código '{codigoNormalizado}' no existe en el inventario local.");
            }

            if (item.CantidadReservada < cantidad || item.CantidadDisponible < cantidad)
            {
                return ResultadoDescuentoInventario.Fallido(
                    codigoNormalizado,
                    cantidad,
                    $"No hay suficientes unidades reservadas/disponibles para confirmar '{codigoNormalizado}'.");
            }

            item.ConfirmarReserva(cantidad);

            NotificarCambioInventario();

            return ResultadoDescuentoInventario.Correcto(
                item.Producto.Codigo,
                cantidad,
                item.CantidadDisponible,
                item.CantidadReservada);

        }

        public void NotificarCambioInventario()
        {
            _onInventarioModificado?.Invoke(this);
        }
    }
}