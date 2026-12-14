namespace McKingYa.Persistencia.Modelos;

/// <summary>Fila de la vista v_combos_componentes: un producto dentro de un combo.</summary>
public class ComboComponente
{
    public int ComboId { get; set; }
    public string? ComboNombre { get; set; }
    public decimal ComboPrecio { get; set; }
    public int ProductoId { get; set; }
    public string? ProductoNombre { get; set; }
    public decimal ProductoPrecio { get; set; }
    public int Cantidad { get; set; }
    public decimal SubtotalComponente { get; set; }
}

/// <summary>Componente a asignar a un combo (entrada de sp_asignar_componente_combo).</summary>
public record ComponenteComboInput(int ProductoId, int Cantidad);
