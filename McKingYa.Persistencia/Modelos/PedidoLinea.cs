namespace McKingYa.Persistencia.Modelos;

/// <summary>Línea del detalle de un pedido (vista v_detalle_pedido).</summary>
public class PedidoLinea
{
    public int LineaId { get; set; }
    public int PedidoId { get; set; }
    public int ItemId { get; set; }
    public string? ItemNombre { get; set; }
    public string? ItemTipo { get; set; }
    public int Cantidad { get; set; }

    /// <summary>Precio del ítem al confirmar el pedido (histórico, no cambia con el catálogo).</summary>
    public decimal PrecioUnitario { get; set; }

    public decimal SubtotalLinea { get; set; }
}
