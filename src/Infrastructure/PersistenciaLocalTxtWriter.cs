using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Infrastructure
{
    public static class PersistenciaLocalTxtWriter
    {
        public static void GuardarDatosSede(string directorioSede, DatosSedeLocalDto datos)
        {
            if (string.IsNullOrWhiteSpace(directorioSede))
                throw new ArgumentException("El directorio de la sede es obligatorio.", nameof(directorioSede));

            if (datos == null)
                throw new ArgumentNullException(nameof(datos));

            Directory.CreateDirectory(directorioSede);

            string rutaInventario = Path.Combine(directorioSede, PersistenciaLocalTxtLoader.NombreArchivoInventario);
            string rutaPedidos = Path.Combine(directorioSede, PersistenciaLocalTxtLoader.NombreArchivoPedidos);
            string rutaVentas = Path.Combine(directorioSede, PersistenciaLocalTxtLoader.NombreArchivoVentas);

            GuardarInventario(rutaInventario, datos.Inventario);
            GuardarPedidos(rutaPedidos, datos.Pedidos);
            GuardarVentas(rutaVentas, datos.Ventas);
        }

        public static void GuardarInventario(string filePath, ItemInventarioLocalDto[]? items)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("La ruta del archivo de inventario es obligatoria.", nameof(filePath));

            var sb = new StringBuilder();
            if (items != null)
            {
                for (int i = 0; i < items.Length; i++)
                {
                    ItemInventarioLocalDto? item = items[i];
                    if (item == null)
                        throw new ArgumentException($"El ítem de inventario en la posición {i} es nulo.", nameof(items));

                    if (string.IsNullOrWhiteSpace(item.CodigoProducto) || string.IsNullOrWhiteSpace(item.Nombre))
                        throw new ArgumentException(
                            $"El ítem de inventario en la posición {i} requiere código y nombre.",
                            nameof(items));

                    if (item.Precio < 0m || item.CantidadDisponible < 0 || item.CantidadReservada < 0)
                        throw new ArgumentOutOfRangeException(
                            nameof(items),
                            $"El ítem '{item.CodigoProducto}' contiene valores numéricos negativos.");

                    string codigo = LimpiarCampoPrincipal(item.CodigoProducto);
                    string nombre = LimpiarCampoPrincipal(item.Nombre);
                    string descripcion = LimpiarCampoPrincipal(item.Descripcion);
                    string categoria = LimpiarCampoPrincipal(item.Categoria);
                    string precio = item.Precio.ToString("0.00", CultureInfo.InvariantCulture);
                    string disponible = item.CantidadDisponible.ToString(CultureInfo.InvariantCulture);
                    string reservada = item.CantidadReservada.ToString(CultureInfo.InvariantCulture);

                    sb.Append(codigo).Append('|')
                      .Append(nombre).Append('|')
                      .Append(descripcion).Append('|')
                      .Append(categoria).Append('|')
                      .Append(precio).Append('|')
                      .Append(disponible).Append('|')
                      .Append(reservada)
                      .AppendLine();
                }
            }

            EscribirTextoAtomico(filePath, sb.ToString());
        }

        public static void GuardarPedidos(string filePath, PedidoLocalDto[]? pedidos)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("La ruta del archivo de pedidos es obligatoria.", nameof(filePath));

            var sb = new StringBuilder();
            if (pedidos != null)
            {
                for (int i = 0; i < pedidos.Length; i++)
                {
                    PedidoLocalDto? pedido = pedidos[i];
                    if (pedido == null)
                        throw new ArgumentException($"El pedido en la posición {i} es nulo.", nameof(pedidos));

                    if (string.IsNullOrWhiteSpace(pedido.IdPedido) ||
                        string.IsNullOrWhiteSpace(pedido.CodigoSedeOrigen) ||
                        string.IsNullOrWhiteSpace(pedido.DestinoEntrega) ||
                        string.IsNullOrWhiteSpace(pedido.EstadoPedido))
                    {
                        throw new ArgumentException(
                            $"El pedido en la posición {i} tiene campos obligatorios vacíos.",
                            nameof(pedidos));
                    }

                    if (pedido.MinutosTraslado.HasValue && pedido.MinutosTraslado.Value < 0)
                        throw new ArgumentOutOfRangeException(
                            nameof(pedidos),
                            $"El pedido '{pedido.IdPedido}' tiene MinutosTraslado negativo.");

                    if (pedido.Items == null || pedido.Items.Length == 0)
                        throw new ArgumentException(
                            $"El pedido '{pedido.IdPedido}' debe contener al menos un ítem.",
                            nameof(pedidos));

                    string idPedido = LimpiarCampoPrincipal(pedido.IdPedido);
                    string fechaIso = pedido.FechaCreacion.ToString("o", CultureInfo.InvariantCulture);
                    string sedeOrigen = LimpiarCampoPrincipal(pedido.CodigoSedeOrigen);
                    string destino = LimpiarCampoPrincipal(pedido.DestinoEntrega);
                    string estado = LimpiarCampoPrincipal(pedido.EstadoPedido);
                    string minutos = pedido.MinutosTraslado.HasValue
                        ? pedido.MinutosTraslado.Value.ToString(CultureInfo.InvariantCulture)
                        : string.Empty;
                    string sedes = FormatearSedes(pedido.SedesInvolucradas, sedeOrigen);
                    string itemsSerializados = FormatearLineasItems(pedido.Items, pedido.IdPedido);

                    sb.Append(idPedido).Append('|')
                      .Append(fechaIso).Append('|')
                      .Append(sedeOrigen).Append('|')
                      .Append(destino).Append('|')
                      .Append(estado).Append('|')
                      .Append(minutos).Append('|')
                      .Append(sedes).Append('|')
                      .Append(itemsSerializados)
                      .AppendLine();
                }
            }

            EscribirTextoAtomico(filePath, sb.ToString());
        }

        public static void GuardarVentas(string filePath, VentaLocalDto[]? ventas)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("La ruta del archivo de ventas es obligatoria.", nameof(filePath));

            var sb = new StringBuilder();
            if (ventas != null)
            {
                for (int i = 0; i < ventas.Length; i++)
                {
                    VentaLocalDto? venta = ventas[i];
                    if (venta == null)
                        throw new ArgumentException($"La venta en la posición {i} es nula.", nameof(ventas));

                    if (string.IsNullOrWhiteSpace(venta.IdVenta) ||
                        string.IsNullOrWhiteSpace(venta.IdPedido) ||
                        string.IsNullOrWhiteSpace(venta.CodigoSede) ||
                        string.IsNullOrWhiteSpace(venta.DestinoEntrega))
                    {
                        throw new ArgumentException(
                            $"La venta en la posición {i} tiene campos obligatorios vacíos.",
                            nameof(ventas));
                    }

                    if (venta.MinutosTraslado < 0 || venta.MontoTotal < 0m)
                        throw new ArgumentOutOfRangeException(
                            nameof(ventas),
                            $"La venta '{venta.IdVenta}' contiene minutos o monto total negativos.");

                    if (venta.Items == null || venta.Items.Length == 0)
                        throw new ArgumentException(
                            $"La venta '{venta.IdVenta}' debe contener al menos un ítem.",
                            nameof(ventas));

                    string idVenta = LimpiarCampoPrincipal(venta.IdVenta);
                    string idPedido = LimpiarCampoPrincipal(venta.IdPedido);
                    string fechaIso = venta.FechaTransaccion.ToString("o", CultureInfo.InvariantCulture);
                    string sede = LimpiarCampoPrincipal(venta.CodigoSede);
                    string destino = LimpiarCampoPrincipal(venta.DestinoEntrega);
                    string minutos = venta.MinutosTraslado.ToString(CultureInfo.InvariantCulture);
                    string montoTotal = venta.MontoTotal.ToString("0.00", CultureInfo.InvariantCulture);
                    string itemsSerializados = FormatearLineasItems(venta.Items, venta.IdVenta);

                    sb.Append(idVenta).Append('|')
                      .Append(idPedido).Append('|')
                      .Append(fechaIso).Append('|')
                      .Append(sede).Append('|')
                      .Append(destino).Append('|')
                      .Append(minutos).Append('|')
                      .Append(montoTotal).Append('|')
                      .Append(itemsSerializados)
                      .AppendLine();
                }
            }

            EscribirTextoAtomico(filePath, sb.ToString());
        }

        private static string FormatearSedes(string[]? sedes, string sedePorDefecto)
        {
            if (sedes == null || sedes.Length == 0)
                return sedePorDefecto;

            var sb = new StringBuilder();
            int agregadas = 0;

            for (int i = 0; i < sedes.Length; i++)
            {
                string limpia = LimpiarCampoSede(sedes[i]);
                if (string.IsNullOrEmpty(limpia))
                    continue;

                if (agregadas > 0)
                    sb.Append(',');

                sb.Append(limpia);
                agregadas++;
            }

            return agregadas > 0 ? sb.ToString() : sedePorDefecto;
        }

        private static string FormatearLineasItems(LineaTransaccionLocalDto[] items, string idContenedor)
        {
            var sb = new StringBuilder();

            for (int i = 0; i < items.Length; i++)
            {
                LineaTransaccionLocalDto? linea = items[i];
                if (linea == null)
                    throw new ArgumentException($"El ítem en la posición {i} de '{idContenedor}' es nulo.");

                if (string.IsNullOrWhiteSpace(linea.CodigoProducto) || string.IsNullOrWhiteSpace(linea.Nombre))
                    throw new ArgumentException(
                        $"El ítem en la posición {i} de '{idContenedor}' requiere código y nombre.");

                if (linea.Cantidad <= 0 || linea.PrecioUnitario < 0m)
                    throw new ArgumentOutOfRangeException(
                        nameof(items),
                        $"El ítem '{linea.CodigoProducto}' de '{idContenedor}' tiene cantidad o precio inválido.");

                if (i > 0)
                    sb.Append(';');

                sb.Append(LimpiarSubcampoItem(linea.CodigoProducto)).Append(':')
                  .Append(LimpiarSubcampoItem(linea.Nombre)).Append(':')
                  .Append(LimpiarSubcampoItem(linea.Descripcion)).Append(':')
                  .Append(LimpiarSubcampoItem(linea.Categoria)).Append(':')
                  .Append(linea.Cantidad.ToString(CultureInfo.InvariantCulture)).Append(':')
                  .Append(linea.PrecioUnitario.ToString("0.00", CultureInfo.InvariantCulture));
            }

            return sb.ToString();
        }

        private static string LimpiarCampoPrincipal(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return string.Empty;

            return valor.Trim()
                .Replace("\r", " ")
                .Replace("\n", " ")
                .Replace('|', '/');
        }

        private static string LimpiarCampoSede(string? valor)
        {
            return LimpiarCampoPrincipal(valor).Replace(',', ' ').Trim();
        }

        private static string LimpiarSubcampoItem(string? valor)
        {
            return LimpiarCampoPrincipal(valor)
                .Replace(';', ',')
                .Replace(':', '-');
        }

        private static void EscribirTextoAtomico(string filePath, string contenido)
        {
            string? directorio = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directorio))
            {
                Directory.CreateDirectory(directorio);
            }

            string rutaTemporal = filePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(rutaTemporal, contenido, Encoding.UTF8);
                File.Move(rutaTemporal, filePath, overwrite: true);
            }
            finally
            {
                if (File.Exists(rutaTemporal))
                {
                    File.Delete(rutaTemporal);
                }
            }
        }
    }
}