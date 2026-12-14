namespace McKingYa.Persistencia.Modelos;

public class Categoria
{
    public int Id { get; set; }
    public int CadenaId { get; set; }
    public string? CadenaNombre { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public bool Activa { get; set; }
}
