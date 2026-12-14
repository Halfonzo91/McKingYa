namespace McKingYa.Persistencia.Modelos;

/// <summary>Encabezado del pedido más sus líneas.</summary>
public class PedidoDetalle
{
    public required Pedido Pedido { get; set; }
    public List<PedidoLinea> Lineas { get; set; } = [];
}
