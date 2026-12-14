namespace McKingYa.Servicios.Modelos;

// ---------- Salidas (DTO) ----------

public record CadenaDto(int Id, string Nombre, string? Descripcion, bool Activa);

public record CategoriaDto(int Id, int CadenaId, string? CadenaNombre, string Nombre, bool Activa);

public record ItemDto(
    int Id,
    int CadenaId,
    string? CadenaNombre,
    int CategoriaId,
    string? CategoriaNombre,
    string Tipo,
    string Nombre,
    string? Descripcion,
    decimal Precio,
    string? ImagenUrl,
    bool Disponible);

/// <summary>Catálogo completo para administración (incluye inactivos/no disponibles).</summary>
public record CatalogoAdminDto(
    int CadenaId,
    IReadOnlyList<CategoriaDto> Categorias,
    IReadOnlyList<ItemDto> Items);

// ---------- Entradas (request) ----------

public record CrearCadenaRequest(string Nombre, string? Descripcion);
public record EditarCadenaRequest(string Nombre, string? Descripcion, bool Activa);

public record CrearCategoriaRequest(string Nombre);
public record EditarCategoriaRequest(string Nombre, bool Activa);

/// <summary>Componente de un combo al crear/editar (solo para ítems COMBO).</summary>
public record ComponenteRequest(int ProductoId, int Cantidad);

public record CrearItemRequest(
    int CategoriaId,
    string Tipo,
    string Nombre,
    string? Descripcion,
    decimal Precio,
    string? ImagenUrl,
    bool Disponible,
    IReadOnlyList<ComponenteRequest>? Componentes = null);

/// <summary>
/// Edición de ítem. Si Componentes es null no se tocan los componentes;
/// si viene una lista (incluso vacía), reemplaza a los actuales.
/// </summary>
public record EditarItemRequest(
    int CategoriaId,
    string Nombre,
    string? Descripcion,
    decimal Precio,
    string? ImagenUrl,
    bool Disponible,
    IReadOnlyList<ComponenteRequest>? Componentes = null);
