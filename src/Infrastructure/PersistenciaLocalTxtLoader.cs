using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Infrastructure
{
    public static class PersistenciaLocalTxtLoader
    {
        public const string NombreArchivoInventario = "inventario.txt";
        public const string NombreArchivoPedidos = "pedidos.txt";
        public const string NombreArchivoVentas = "ventas.txt";

        public static DatosSedeLocalDto CargarDatosSede(string directorioSede, string codigoSede)
        {
            if (string.IsNullOrWhiteSpace(directorioSede))
                throw new ArgumentException("El directorio de la sede es obligatorio.", nameof(directorioSede));

            if (string.IsNullOrWhiteSpace(codigoSede))
                throw new ArgumentException("El código de la sede es obligatorio.", nameof(codigoSede));

            string rutaInventario = Path.Combine(directorioSede, NombreArchivoInventario);
            string rutaPedidos = Path.Combine(directorioSede, NombreArchivoPedidos);
            string rutaVentas = Path.Combine(directorioSede, NombreArchivoVentas);

            return new DatosSedeLocalDto
            {
                CodigoSede = codigoSede.Trim(),
                Inventario = CargarInventario(rutaInventario),
                Pedidos = CargarPedidos(rutaPedidos),
                Ventas = CargarVentas(rutaVentas)
            };
        }

        public static ItemInventarioLocalDto[] CargarInventario(string filePath)
        {
            if (!File.Exists(filePath))
                return Array.Empty<ItemInventarioLocalDto>();

            string[] lineas = File.ReadAllLines(filePath, Encoding.UTF8);
            var buffer = new ItemInventarioLocalDto[lineas.Length];
            int cantidad = 0;

            for (int i = 0; i < lineas.Length; i++)
            {
                string linea = lineas[i];
                if (string.IsNullOrWhiteSpace(linea))
                    continue;

                buffer[cantidad++] = ParsearLineaInventario(linea, i + 1);
            }

            if (cantidad == buffer.Length)
                return buffer;

            var resultado = new ItemInventarioLocalDto[cantidad];
            Array.Copy(buffer, resultado, cantidad);
            return resultado;
        }

        public static PedidoLocalDto[] CargarPedidos(string filePath)
        {
            if (!File.Exists(filePath))
                return Array.Empty<PedidoLocalDto>();

            string[] lineas = File.ReadAllLines(filePath, Encoding.UTF8);
            var buffer = new PedidoLocalDto[lineas.Length];
            int cantidad = 0;

            for (int i = 0; i < lineas.Length; i++)
            {
                string linea = lineas[i];
                if (string.IsNullOrWhiteSpace(linea))
                    continue;

                buffer[cantidad++] = ParsearLineaPedido(linea, i + 1);
            }

            if (cantidad == buffer.Length)
                return buffer;

            var resultado = new PedidoLocalDto[cantidad];
            Array.Copy(buffer, resultado, cantidad);
            return resultado;
        }

        public static VentaLocalDto[] CargarVentas(string filePath)
        {
            if (!File.Exists(filePath))
                return Array.Empty<VentaLocalDto>();

            string[] lineas = File.ReadAllLines(filePath, Encoding.UTF8);
            var buffer = new VentaLocalDto[lineas.Length];
            int cantidad = 0;

            for (int i = 0; i < lineas.Length; i++)
            {
                string linea = lineas[i];
                if (string.IsNullOrWhiteSpace(linea))
                    continue;

                buffer[cantidad++] = ParsearLineaVenta(linea, i + 1);
            }

            if (cantidad == buffer.Length)
                return buffer;

            var resultado = new VentaLocalDto[cantidad];
            Array.Copy(buffer, resultado, cantidad);
            return resultado;
        }

        private static ItemInventarioLocalDto ParsearLineaInventario(string linea, int numeroLinea)
        {
            string[] campos = linea.Split('|');
            if (campos.Length != 7)
                throw new FormatException(
                    $"Formato inválido en inventario.txt (línea {numeroLinea}): se esperaban 7 columnas y se encontraron {campos.Length}.");

            string codigo = campos[0].Trim();
            string nombre = campos[1].Trim();
            string descripcion = campos[2].Trim();
            string categoria = campos[3].Trim();

            if (string.IsNullOrWhiteSpace(codigo) || string.IsNullOrWhiteSpace(nombre))
                throw new FormatException(
                    $"Formato inválido en inventario.txt (línea {numeroLinea}): código y nombre son obligatorios.");

            if (!decimal.TryParse(campos[4].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal precio) || precio < 0m)
                throw new FormatException(
                    $"Precio inválido en inventario.txt (línea {numeroLinea}): '{campos[4]}'.");

            if (!int.TryParse(campos[5].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int disponible) || disponible < 0)
                throw new FormatException(
                    $"CantidadDisponible inválida en inventario.txt (línea {numeroLinea}): '{campos[5]}'.");

            if (!int.TryParse(campos[6].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int reservada) || reservada < 0)
                throw new FormatException(
                    $"CantidadReservada inválida en inventario.txt (línea {numeroLinea}): '{campos[6]}'.");

            return new ItemInventarioLocalDto
            {
                CodigoProducto = codigo,
                Nombre = nombre,
                Descripcion = descripcion,
                Categoria = categoria,
                Precio = precio,
                CantidadDisponible = disponible,
                CantidadReservada = reservada
            };
        }

        private static PedidoLocalDto ParsearLineaPedido(string linea, int numeroLinea)
        {
            string[] campos = linea.Split('|');
            if (campos.Length != 8)
                throw new FormatException(
                    $"Formato inválido en pedidos.txt (línea {numeroLinea}): se esperaban 8 columnas y se encontraron {campos.Length}.");

            string idPedido = campos[0].Trim();
            if (string.IsNullOrWhiteSpace(idPedido))
                throw new FormatException($"IdPedido vacío en pedidos.txt (línea {numeroLinea}).");

            if (!DateTime.TryParse(
                    campos[1].Trim(),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out DateTime fechaCreacion))
            {
                throw new FormatException(
                    $"FechaCreacion inválida en pedidos.txt (línea {numeroLinea}): '{campos[1]}'.");
            }

            string sedeOrigen = campos[2].Trim();
            string destino = campos[3].Trim();
            string estado = campos[4].Trim();

            if (string.IsNullOrWhiteSpace(sedeOrigen) || string.IsNullOrWhiteSpace(destino) || string.IsNullOrWhiteSpace(estado))
                throw new FormatException(
                    $"Sede, destino o estado vacío en pedidos.txt (línea {numeroLinea}).");

            int? minutosTraslado = null;
            string textoMinutos = campos[5].Trim();
            if (!string.IsNullOrEmpty(textoMinutos))
            {
                if (!int.TryParse(textoMinutos, NumberStyles.Integer, CultureInfo.InvariantCulture, out int minutos) || minutos < 0)
                    throw new FormatException(
                        $"MinutosTraslado inválido en pedidos.txt (línea {numeroLinea}): '{campos[5]}'.");

                minutosTraslado = minutos;
            }

            string[] sedes = ParsearSedes(campos[6], sedeOrigen);
            LineaTransaccionLocalDto[] items = ParsearLineasItems(campos[7], "pedidos.txt", numeroLinea);

            return new PedidoLocalDto
            {
                IdPedido = idPedido,
                FechaCreacion = fechaCreacion,
                CodigoSedeOrigen = sedeOrigen,
                DestinoEntrega = destino,
                EstadoPedido = estado,
                MinutosTraslado = minutosTraslado,
                SedesInvolucradas = sedes,
                Items = items
            };
        }

        private static VentaLocalDto ParsearLineaVenta(string linea, int numeroLinea)
        {
            string[] campos = linea.Split('|');
            if (campos.Length != 8)
                throw new FormatException(
                    $"Formato inválido en ventas.txt (línea {numeroLinea}): se esperaban 8 columnas y se encontraron {campos.Length}.");

            string idVenta = campos[0].Trim();
            string idPedido = campos[1].Trim();
            if (string.IsNullOrWhiteSpace(idVenta) || string.IsNullOrWhiteSpace(idPedido))
                throw new FormatException($"IdVenta o IdPedido vacío en ventas.txt (línea {numeroLinea}).");

            if (!DateTime.TryParse(
                    campos[2].Trim(),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out DateTime fechaTransaccion))
            {
                throw new FormatException(
                    $"FechaTransaccion inválida en ventas.txt (línea {numeroLinea}): '{campos[2]}'.");
            }

            string codigoSede = campos[3].Trim();
            string destino = campos[4].Trim();
            if (string.IsNullOrWhiteSpace(codigoSede) || string.IsNullOrWhiteSpace(destino))
                throw new FormatException($"Código de sede o destino vacío en ventas.txt (línea {numeroLinea}).");

            if (!int.TryParse(campos[5].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int minutosTraslado) || minutosTraslado < 0)
                throw new FormatException(
                    $"MinutosTraslado inválido en ventas.txt (línea {numeroLinea}): '{campos[5]}'.");

            if (!decimal.TryParse(campos[6].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal montoTotal) || montoTotal < 0m)
                throw new FormatException(
                    $"MontoTotal inválido en ventas.txt (línea {numeroLinea}): '{campos[6]}'.");

            LineaTransaccionLocalDto[] items = ParsearLineasItems(campos[7], "ventas.txt", numeroLinea);

            return new VentaLocalDto
            {
                IdVenta = idVenta,
                IdPedido = idPedido,
                FechaTransaccion = fechaTransaccion,
                CodigoSede = codigoSede,
                DestinoEntrega = destino,
                MinutosTraslado = minutosTraslado,
                MontoTotal = montoTotal,
                Items = items
            };
        }

        private static string[] ParsearSedes(string campoSedes, string sedePorDefecto)
        {
            if (string.IsNullOrWhiteSpace(campoSedes))
                return new[] { sedePorDefecto };

            string[] partes = campoSedes.Split(',');
            var buffer = new string[partes.Length];
            int cantidad = 0;

            for (int i = 0; i < partes.Length; i++)
            {
                string sede = partes[i].Trim();
                if (!string.IsNullOrEmpty(sede))
                    buffer[cantidad++] = sede;
            }

            if (cantidad == 0)
                return new[] { sedePorDefecto };

            if (cantidad == buffer.Length)
                return buffer;

            var resultado = new string[cantidad];
            Array.Copy(buffer, resultado, cantidad);
            return resultado;
        }

        private static LineaTransaccionLocalDto[] ParsearLineasItems(
            string campoItems,
            string nombreArchivo,
            int numeroLinea)
        {
            if (string.IsNullOrWhiteSpace(campoItems))
                throw new FormatException(
                    $"La lista de ítems es obligatoria en {nombreArchivo} (línea {numeroLinea}).");

            string[] entradas = campoItems.Split(';');
            var buffer = new LineaTransaccionLocalDto[entradas.Length];
            int cantidad = 0;

            for (int i = 0; i < entradas.Length; i++)
            {
                string entrada = entradas[i].Trim();
                if (string.IsNullOrEmpty(entrada))
                    continue;

                string[] partes = entrada.Split(':');
                if (partes.Length != 6)
                    throw new FormatException(
                        $"Ítem mal formado en {nombreArchivo} (línea {numeroLinea}): se esperaban 6 subcampos separados por ':'.");

                string codigo = partes[0].Trim();
                string nombre = partes[1].Trim();
                string descripcion = partes[2].Trim();
                string categoria = partes[3].Trim();

                if (string.IsNullOrWhiteSpace(codigo) || string.IsNullOrWhiteSpace(nombre))
                    throw new FormatException(
                        $"Código o nombre de producto vacío en ítem de {nombreArchivo} (línea {numeroLinea}).");

                if (!int.TryParse(partes[4].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int unidades) || unidades <= 0)
                    throw new FormatException(
                        $"Cantidad inválida en ítem '{codigo}' de {nombreArchivo} (línea {numeroLinea}): '{partes[4]}'.");

                if (!decimal.TryParse(partes[5].Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal precioUnitario) || precioUnitario < 0m)
                    throw new FormatException(
                        $"PrecioUnitario inválido en ítem '{codigo}' de {nombreArchivo} (línea {numeroLinea}): '{partes[5]}'.");

                buffer[cantidad++] = new LineaTransaccionLocalDto
                {
                    CodigoProducto = codigo,
                    Nombre = nombre,
                    Descripcion = descripcion,
                    Categoria = categoria,
                    Cantidad = unidades,
                    PrecioUnitario = precioUnitario
                };
            }

            if (cantidad == 0)
                throw new FormatException(
                    $"No se encontraron ítems válidos en {nombreArchivo} (línea {numeroLinea}).");

            if (cantidad == buffer.Length)
                return buffer;

            var resultado = new LineaTransaccionLocalDto[cantidad];
            Array.Copy(buffer, resultado, cantidad);
            return resultado;
        }
    }
}