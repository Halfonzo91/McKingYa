using McKingYa.Persistencia.Modelos;
using McKingYa.Persistencia.Repositorios;
using McKingYa.Servicios.Modelos;

namespace McKingYa.Servicios;

public interface IPedidoServicio
{
    /// <summary>Cotiza el carrito con precios vigentes, sin guardar nada.</summary>
    Task<VistaPreviaDto> VistaPreviaAsync(VistaPreviaRequest request);

    /// <summary>
    /// Revalida todo (cliente, cadena única, cantidades, disponibilidad y
    /// precios aceptados) y delega el guardado en el repositorio transaccional.
    /// </summary>
    Task<PedidoConfirmadoDto> ConfirmarAsync(ConfirmarPedidoRequest request);

    Task<IReadOnlyList<PedidoResumenDto>> ObtenerHistorialAsync(int clienteId);
    Task<PedidoDetalleDto> ObtenerDetalleAsync(int pedidoId);
}

/// <summary>
/// Casos de uso de pedidos (Etapa 3). No ejecuta SQL ni depende de HTTP:
/// valida contra las interfaces de repositorio y calcula los importes con
/// los precios vigentes; al confirmar, rechaza si el precio aceptado o la
/// disponibilidad cambiaron respecto de la vista previa.
/// </summary>
public class PedidoServicio(
    IClienteRepositorio clienteRepositorio,
    ICadenaRepositorio cadenaRepositorio,
    IItemRepositorio itemRepositorio,
    IPedidoRepositorio pedidoRepositorio) : IPedidoServicio
{
    public async Task<VistaPreviaDto> VistaPreviaAsync(VistaPreviaRequest request)
    {
        var lineas = Consolidar(request.Items);

        var validadas = await ValidarCarritoAsync(request.CadenaId, lineas, esConfirmacion: false);

        var dtoLineas = validadas
            .Select(v => new LineaVistaPreviaDto(
                v.Item.Id, v.Item.Nombre, v.Cantidad, v.Item.Precio, v.Item.Precio * v.Cantidad))
            .ToList();

        return new VistaPreviaDto(request.CadenaId, dtoLineas, dtoLineas.Sum(l => l.Subtotal));
    }

    public async Task<PedidoConfirmadoDto> ConfirmarAsync(ConfirmarPedidoRequest request)
    {
        // 1) El cliente indicado debe existir y estar activo.
        var cliente = await clienteRepositorio.ObtenerPorIdAsync(request.ClienteId)
            ?? throw new ValidacionNegocioException("El cliente indicado no existe.");
        if (!cliente.Activo)
            throw new ValidacionNegocioException("El cliente indicado está inactivo.");

        var lineas = ConsolidarConfirmacion(request.Items);

        // 2) Revalidar la selección completa (una sola cadena, ítems vigentes).
        var validadas = await ValidarCarritoAsync(request.CadenaId, lineas, esConfirmacion: true);

        // 3) Comparar contra los precios aceptados en la vista previa.
        foreach (var (item, cantidad, precioAceptado) in validadas)
        {
            if (precioAceptado != item.Precio)
            {
                throw new CambiosEnPedidoException(
                    $"El precio de '{item.Nombre}' cambió de {precioAceptado} a {item.Precio}. " +
                    "Es necesario solicitar una nueva vista previa.");
            }
        }

        // 4) Guardar por el repositorio transaccional (sp_registrar_pedido en MySQL).
        var resultado = await pedidoRepositorio.RegistrarAsync(
            request.ClienteId,
            request.CadenaId,
            validadas.Select(v => new PedidoItem(v.Item.Id, v.Cantidad)).ToList());

        return new PedidoConfirmadoDto(resultado.PedidoId, "CONFIRMADO", resultado.Total);
    }

    public async Task<IReadOnlyList<PedidoResumenDto>> ObtenerHistorialAsync(int clienteId)
    {
        _ = await clienteRepositorio.ObtenerPorIdAsync(clienteId)
            ?? throw new RecursoNoEncontradoException("El cliente indicado no existe.");

        var pedidos = await pedidoRepositorio.ObtenerPorClienteAsync(clienteId);
        return pedidos
            .Select(p => new PedidoResumenDto(
                p.Id, p.ClienteId, p.CadenaId, p.CadenaNombre,
                p.FechaCreacion, p.Estado, p.Total))
            .ToList();
    }

    public async Task<PedidoDetalleDto> ObtenerDetalleAsync(int pedidoId)
    {
        var detalle = await pedidoRepositorio.ObtenerDetalleAsync(pedidoId)
            ?? throw new RecursoNoEncontradoException("El pedido indicado no existe.");

        var p = detalle.Pedido;
        return new PedidoDetalleDto(
            p.Id, p.ClienteId, p.CadenaId, p.CadenaNombre,
            p.FechaCreacion, p.Estado, p.Total,
            detalle.Lineas
                .Select(l => new LineaDetalleDto(
                    l.ItemId, l.ItemNombre, l.ItemTipo,
                    l.Cantidad, l.PrecioUnitario, l.SubtotalLinea))
                .ToList());
    }

    // ---------- Validación del carrito ----------

    private sealed record LineaInterna(int ItemId, int Cantidad, decimal? PrecioAceptado);

    private sealed record LineaValidada(Item Item, int Cantidad, decimal? PrecioAceptado);

    private static List<LineaInterna> Consolidar(IReadOnlyList<LineaPedidoRequest> items)
    {
        if (items is null || items.Count == 0)
            throw new ValidacionNegocioException("El pedido debe contener al menos un ítem.");

        foreach (var linea in items)
        {
            if (linea.ItemId <= 0)
                throw new ValidacionNegocioException("Los identificadores de ítem deben ser válidos.");
            if (linea.Cantidad <= 0)
                throw new ValidacionNegocioException("Las cantidades deben ser positivas.");
        }

        // Si un ítem se repite, se suma en una sola línea (igual que el procedimiento).
        return items
            .GroupBy(i => i.ItemId)
            .Select(g => new LineaInterna(g.Key, g.Sum(i => i.Cantidad), null))
            .ToList();
    }

    private static List<LineaInterna> ConsolidarConfirmacion(IReadOnlyList<LineaConfirmacionRequest> items)
    {
        if (items is null || items.Count == 0)
            throw new ValidacionNegocioException("El pedido debe contener al menos un ítem.");

        foreach (var linea in items)
        {
            if (linea.ItemId <= 0)
                throw new ValidacionNegocioException("Los identificadores de ítem deben ser válidos.");
            if (linea.Cantidad <= 0)
                throw new ValidacionNegocioException("Las cantidades deben ser positivas.");
            if (linea.PrecioUnitario <= 0)
                throw new ValidacionNegocioException(
                    "Cada línea debe indicar el precio unitario aceptado en la vista previa.");
        }

        return items
            .GroupBy(i => i.ItemId)
            .Select(g =>
            {
                if (g.Select(i => i.PrecioUnitario).Distinct().Count() > 1)
                    throw new ValidacionNegocioException(
                        "Un mismo ítem no puede tener dos precios aceptados distintos.");

                return new LineaInterna(g.Key, g.Sum(i => i.Cantidad), g.First().PrecioUnitario);
            })
            .ToList();
    }

    private async Task<List<LineaValidada>> ValidarCarritoAsync(
        int cadenaId, IReadOnlyList<LineaInterna> lineas, bool esConfirmacion)
    {
        var cadena = await cadenaRepositorio.ObtenerPorIdAsync(cadenaId)
            ?? throw new ValidacionNegocioException("La cadena indicada no existe.");
        if (!cadena.Activa)
            throw new ValidacionNegocioException("La cadena indicada está inactiva.");

        var validadas = new List<LineaValidada>();

        foreach (var linea in lineas)
        {
            var item = await itemRepositorio.ObtenerPorIdAsync(linea.ItemId)
                ?? throw new ValidacionNegocioException($"El ítem {linea.ItemId} no existe.");

            if (item.CadenaId != cadenaId)
                throw new ValidacionNegocioException(
                    $"El ítem '{item.Nombre}' pertenece a otra cadena: el pedido no puede mezclar cadenas.");

            if (!item.Disponible)
            {
                // En la vista previa es un dato inválido; al confirmar, la
                // disponibilidad cambió desde la cotización -> reconfirmación.
                if (esConfirmacion)
                    throw new CambiosEnPedidoException(
                        $"El ítem '{item.Nombre}' dejó de estar disponible. " +
                        "Es necesario solicitar una nueva vista previa.");
                throw new ValidacionNegocioException($"El ítem '{item.Nombre}' no está disponible.");
            }

            validadas.Add(new LineaValidada(item, linea.Cantidad, linea.PrecioAceptado));
        }

        return validadas;
    }
}
