namespace McKingYa.Persistencia.Modelos;

/// <summary>Producto individual (PRODUCTO) o COMBO del catálogo de una cadena.</summary>
public class Item
{
    public int Id { get; set; }
    public int CadenaId { get; set; }
    public string? CadenaNombre { get; set; }
    public int CategoriaId { get; set; }
    public string? CategoriaNombre { get; set; }

    /// <summary>PRODUCTO o COMBO (ENUM de MySQL).</summary>
    public string Tipo { get; set; } = string.Empty;

    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public decimal Precio { get; set; }
    public string? ImagenUrl { get; set; }
    public bool Disponible { get; set; }
}
