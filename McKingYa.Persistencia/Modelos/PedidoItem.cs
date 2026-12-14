namespace McKingYa.Persistencia.Modelos;

/// <summary>Ítem pedido por el cliente (entrada de sp_registrar_pedido).</summary>
public record PedidoItem(int ItemId, int Cantidad);

/// <summary>Resultado de registrar un pedido: número nuevo y total calculado en MySQL.</summary>
public record ResultadoRegistroPedido(int PedidoId, decimal Total);
