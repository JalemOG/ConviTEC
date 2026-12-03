using System;
using DataStructures;

namespace Core
{
    public sealed class CatalogoGlobalService
    {
        public const int CantidadSedesEsperadas = 4;

        private sealed class EntradaCatalogoGlobal
        {
            private readonly string[] _codigosSedes;
            private readonly int[] _disponiblesPorSede;
            private readonly int[] _reservadasPorSede;

            public Producto Producto { get; private set; }

            public EntradaCatalogoGlobal(string[] codigosSedes, Producto producto)
            {
                _codigosSedes = codigosSedes;
                _disponiblesPorSede = new int[codigosSedes.Length];
                _reservadasPorSede = new int[codigosSedes.Length];
                Producto = producto;
            }

            public void ActualizarProducto(Producto producto)
            {
                if (producto != null)
                {
                    Producto = producto;
                }
            }

            public bool EstablecerStockSede(int indiceSede, int disponibles, int reservadas)
            {
                if (indiceSede < 0 || indiceSede >= _codigosSedes.Length)
                    return false;

                _disponiblesPorSede[indiceSede] = disponibles;
                _reservadasPorSede[indiceSede] = reservadas;
                return true;
            }

            public ResumenCatalogoGlobalDto AProyectoDto()
            {
                var detalle = new DisponibilidadSedeDto[_codigosSedes.Length];
                for (int i = 0; i < _codigosSedes.Length; i++)
                {
                    detalle[i] = new DisponibilidadSedeDto(
                        codigoSede: _codigosSedes[i],
                        unidadesDisponibles: _disponiblesPorSede[i],
                        unidadesReservadas: _reservadasPorSede[i]);
                }

                return new ResumenCatalogoGlobalDto(
                    codigoProducto: Producto.Codigo,
                    nombreProducto: Producto.Nombre,
                    categoria: Producto.Categoria,
                    precio: Producto.Precio,
                    disponibilidadPorSede: detalle);
            }
        }

        private readonly ArbolAvl<string, EntradaCatalogoGlobal> _arbolGlobal;
        private readonly string[] _codigosSedes;

        public string[] CodigosSedes
        {
            get
            {
                var copia = new string[_codigosSedes.Length];
                Array.Copy(_codigosSedes, copia, _codigosSedes.Length);
                return copia;
            }
        }

        public CatalogoGlobalService(string[] codigosSedes)
        {
            if (codigosSedes == null)
                throw new ArgumentNullException(nameof(codigosSedes));

            if (codigosSedes.Length != CantidadSedesEsperadas)
                throw new ArgumentException(
                    $"Se deben configurar exactamente {CantidadSedesEsperadas} sedes para el catálogo global.",
                    nameof(codigosSedes));

            _codigosSedes = new string[CantidadSedesEsperadas];
            for (int i = 0; i < CantidadSedesEsperadas; i++)
            {
                if (string.IsNullOrWhiteSpace(codigosSedes[i]))
                    throw new ArgumentException($"El código de la sede en la posición {i} es inválido.", nameof(codigosSedes));

                string normalizado = codigosSedes[i].Trim().ToUpperInvariant();
                for (int j = 0; j < i; j++)
                {
                    if (string.Equals(_codigosSedes[j], normalizado, StringComparison.OrdinalIgnoreCase))
                        throw new ArgumentException($"Código de sede duplicado en catálogo global: '{normalizado}'.", nameof(codigosSedes));
                }

                _codigosSedes[i] = normalizado;
            }

            _arbolGlobal = new ArbolAvl<string, EntradaCatalogoGlobal>();
        }

        public bool ActualizarDisponibilidadSede(
            string codigoSede,
            Producto producto,
            int unidadesDisponibles,
            int unidadesReservadas = 0)
        {
            if (producto == null)
                throw new ArgumentNullException(nameof(producto));

            if (unidadesDisponibles < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(unidadesDisponibles),
                    "Las unidades disponibles no pueden ser negativas.");

            if (unidadesReservadas < 0)
                throw new ArgumentOutOfRangeException(
                    nameof(unidadesReservadas),
                    "Las unidades reservadas no pueden ser negativas.");

            int indiceSede = BuscarIndiceSede(codigoSede);
            if (indiceSede == -1)
                return false;

            string claveProducto = NormalizarClave(producto.Codigo);
            if (!_arbolGlobal.Buscar(claveProducto, out EntradaCatalogoGlobal? entrada) || entrada == null)
            {
                entrada = new EntradaCatalogoGlobal(_codigosSedes, producto);
                _arbolGlobal.Insertar(claveProducto, entrada);
            }
            else
            {
                entrada.ActualizarProducto(producto);
            }

            return entrada.EstablecerStockSede(indiceSede, unidadesDisponibles, unidadesReservadas);
        }

        public void SincronizarDesdeInventarioLocal(InventarioLocal inventarioLocal)
        {
            if (inventarioLocal == null)
                throw new ArgumentNullException(nameof(inventarioLocal));

            int indiceSede = BuscarIndiceSede(inventarioLocal.CodigoSede);
            if (indiceSede == -1)
                throw new InvalidOperationException(
                    $"La sede '{inventarioLocal.CodigoSede}' no está registrada entre las sedes del catálogo global.");

            ResumenInventarioLocal[] listadoLocal = inventarioLocal.ObtenerListadoInventario();
            for (int i = 0; i < listadoLocal.Length; i++)
            {
                ResumenInventarioLocal resumen = listadoLocal[i];
                string claveProducto = NormalizarClave(resumen.CodigoProducto);

                Producto productoReferencia;
                string descripcion = string.Empty;
                if (inventarioLocal.TryObtenerItem(claveProducto, out ItemInventarioSede? itemReal) && itemReal != null)
                {
                    productoReferencia = itemReal.Producto;
                }
                else
                {
                    productoReferencia = new Producto(
                        codigo: resumen.CodigoProducto,
                        nombre: resumen.NombreProducto,
                        descripcion: descripcion,
                        categoria: resumen.Categoria,
                        precio: resumen.Precio);
                }

                ActualizarDisponibilidadSede(
                    codigoSede: inventarioLocal.CodigoSede,
                    producto: productoReferencia,
                    unidadesDisponibles: resumen.UnidadesDisponibles,
                    unidadesReservadas: resumen.UnidadesReservadas);
            }
        }

        public bool TryObtenerProducto(string codigoProducto, out ResumenCatalogoGlobalDto? resumen)
        {
            string clave = NormalizarClave(codigoProducto);
            if (string.IsNullOrEmpty(clave))
            {
                resumen = null;
                return false;
            }

            if (_arbolGlobal.Buscar(clave, out EntradaCatalogoGlobal? entrada) && entrada != null)
            {
                resumen = entrada.AProyectoDto();
                return true;
            }

            resumen = null;
            return false;
        }

        public ResumenCatalogoGlobalDto[] ObtenerCatalogoGlobal()
        {
            EntradaCatalogoGlobal[] entradasOrdenadas = _arbolGlobal.ObtenerEnOrden();
            var resultado = new ResumenCatalogoGlobalDto[entradasOrdenadas.Length];

            for (int i = 0; i < entradasOrdenadas.Length; i++)
            {
                resultado[i] = entradasOrdenadas[i].AProyectoDto();
            }

            return resultado;
        }

        private int BuscarIndiceSede(string? codigoSede)
        {
            if (string.IsNullOrWhiteSpace(codigoSede))
                return -1;

            string normalizada = codigoSede.Trim().ToUpperInvariant();
            for (int i = 0; i < _codigosSedes.Length; i++)
            {
                if (string.Equals(_codigosSedes[i], normalizada, StringComparison.OrdinalIgnoreCase))
                    return i;
            }

            return -1;
        }

        private static string NormalizarClave(string? codigoProducto)
        {
            return string.IsNullOrWhiteSpace(codigoProducto)
                ? string.Empty
                : codigoProducto.Trim().ToUpperInvariant();
        }
    }
}