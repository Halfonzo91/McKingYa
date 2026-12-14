namespace McKingYa.Servicios.Modelos;

// ---------- Entradas ----------

/// <summary>Línea del carrito para la vista previa: ítem y cantidad.</summary>
public record LineaPedidoRequest(int ItemId, int Cantidad);

/// <summary>Línea para confirmar: agrega el precio unitario aceptado en la vista previa.</summary>
public record LineaConfirmacionRequest(int ItemId, int Cantidad, decimal PrecioUnitario);

public record VistaPreviaRequest(int CadenaId, IReadOnlyList<LineaPedidoRequest> Items);

public record ConfirmarPedidoRequest(
    int ClienteId,
    int CadenaId,
    IReadOnlyList<LineaConfirmacionRequest> Items);

// ---------- Salidas ----------

public record LineaVistaPreviaDto(
    int ItemId, string? ItemNombre, int Cantidad, decimal PrecioUnitario, decimal Subtotal);

/// <summary>Cotización sin guardar: líneas con precios vigentes y total.</summary>
public record VistaPreviaDto(
    int CadenaId, IReadOnlyList<LineaVistaPreviaDto> Lineas, decimal Total);

public record PedidoConfirmadoDto(int PedidoId, string Estado, decimal Total);

public record PedidoResumenDto(
    int Id, int ClienteId, int CadenaId, string? CadenaNombre,
    DateTime FechaCreacion, string Estado, decimal Total);

public record LineaDetalleDto(
    int ItemId, string? ItemNombre, string? ItemTipo,
    int Cantidad, decimal PrecioUnitario, decimal Subtotal);

public record PedidoDetalleDto(
    int Id, int ClienteId, int CadenaId, string? CadenaNombre,
    DateTime FechaCreacion, string Estado, decimal Total,
    IReadOnlyList<LineaDetalleDto> Lineas);
