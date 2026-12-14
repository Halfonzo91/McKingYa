using McKingYa.Persistencia.Modelos;
using McKingYa.Persistencia.Repositorios;
using McKingYa.Servicios.Modelos;

namespace McKingYa.Servicios;

public interface ICatalogoServicio
{
    Task<IReadOnlyList<CadenaDto>> ListarCadenasActivasAsync();
    Task<IReadOnlyList<CadenaDto>> ListarCadenasAdminAsync();

    /// <summary>Menú disponible para pedidos, con búsqueda por nombre y filtro por categoría.</summary>
    Task<IReadOnlyList<ItemDto>> ObtenerMenuAsync(int cadenaId, string? busqueda, int? categoriaId);

    /// <summary>Catálogo de administración: incluye categorías/ítems inactivos o no disponibles.</summary>
    Task<CatalogoAdminDto> ObtenerCatalogoAdminAsync(int cadenaId);

    Task<CadenaDto> CrearCadenaAsync(CrearCadenaRequest request);
    Task<CadenaDto> EditarCadenaAsync(int id, EditarCadenaRequest request);

    Task<CategoriaDto> CrearCategoriaAsync(int cadenaId, CrearCategoriaRequest request);
    Task<CategoriaDto> EditarCategoriaAsync(int id, EditarCategoriaRequest request);

    Task<ItemDto> CrearItemAsync(int cadenaId, CrearItemRequest request);
    Task<ItemDto> EditarItemAsync(int id, EditarItemRequest request);
}

/// <summary>
/// Casos de uso de catálogo (Etapa 3). No ejecuta SQL ni depende de HTTP:
/// solo valida reglas de negocio y delega en los repositorios.
/// El menú público usa ítems disponibles de cadenas activas; la consulta
/// de administración muestra también los registros inactivos.
/// </summary>
public class CatalogoServicio(
    ICadenaRepositorio cadenaRepositorio,
    ICategoriaRepositorio categoriaRepositorio,
    IItemRepositorio itemRepositorio) : ICatalogoServicio
{
    // ---------- Consultas ----------

    public async Task<IReadOnlyList<CadenaDto>> ListarCadenasActivasAsync()
        => (await cadenaRepositorio.ListarActivasAsync()).Select(ADto).ToList();

    public async Task<IReadOnlyList<CadenaDto>> ListarCadenasAdminAsync()
        => (await cadenaRepositorio.ListarTodasAsync()).Select(ADto).ToList();

    public async Task<IReadOnlyList<ItemDto>> ObtenerMenuAsync(int cadenaId, string? busqueda, int? categoriaId)
    {
        var cadena = await ObtenerCadenaExistenteAsync(cadenaId);
        if (!cadena.Activa)
            throw new ValidacionNegocioException("La cadena está inactiva y no tiene menú disponible.");

        var items = await itemRepositorio.ListarMenuAsync(cadenaId, busqueda, categoriaId);
        return items.Select(ADto).ToList();
    }

    public async Task<CatalogoAdminDto> ObtenerCatalogoAdminAsync(int cadenaId)
    {
        await ObtenerCadenaExistenteAsync(cadenaId);

        var categorias = await categoriaRepositorio.ListarTodasPorCadenaAsync(cadenaId);
        var items = await itemRepositorio.ListarPorCadenaAdminAsync(cadenaId);

        return new CatalogoAdminDto(
            cadenaId,
            categorias.Select(ADto).ToList(),
            items.Select(ADto).ToList());
    }

    // ---------- Cadenas ----------

    public async Task<CadenaDto> CrearCadenaAsync(CrearCadenaRequest request)
    {
        ValidarNombre(request.Nombre);
        var id = await cadenaRepositorio.CrearAsync(request.Nombre.Trim(), request.Descripcion);
        return ADto(await cadenaRepositorio.ObtenerPorIdAsync(id)
            ?? throw new RecursoNoEncontradoException("La cadena creada no se pudo recuperar."));
    }

    public async Task<CadenaDto> EditarCadenaAsync(int id, EditarCadenaRequest request)
    {
        await ObtenerCadenaExistenteAsync(id);
        ValidarNombre(request.Nombre);

        await cadenaRepositorio.EditarAsync(id, request.Nombre.Trim(), request.Descripcion, request.Activa);
        return ADto(await cadenaRepositorio.ObtenerPorIdAsync(id)
            ?? throw new RecursoNoEncontradoException("La cadena editada no se pudo recuperar."));
    }

    // ---------- Categorías ----------

    public async Task<CategoriaDto> CrearCategoriaAsync(int cadenaId, CrearCategoriaRequest request)
    {
        await ObtenerCadenaExistenteAsync(cadenaId);
        ValidarNombre(request.Nombre);

        var id = await categoriaRepositorio.CrearAsync(cadenaId, request.Nombre.Trim());
        return ADto(await categoriaRepositorio.ObtenerPorIdAsync(id)
            ?? throw new RecursoNoEncontradoException("La categoría creada no se pudo recuperar."));
    }

    public async Task<CategoriaDto> EditarCategoriaAsync(int id, EditarCategoriaRequest request)
    {
        var categoria = await ObtenerCategoriaExistenteAsync(id);
        ValidarNombre(request.Nombre);

        await categoriaRepositorio.EditarAsync(id, request.Nombre.Trim(), request.Activa);
        var editada = await categoriaRepositorio.ObtenerPorIdAsync(id);
        return ADto(editada ?? categoria);
    }

    // ---------- Ítems (productos y combos) ----------

    public async Task<ItemDto> CrearItemAsync(int cadenaId, CrearItemRequest request)
    {
        await ObtenerCadenaExistenteAsync(cadenaId);
        ValidarNombre(request.Nombre);
        ValidarPrecio(request.Precio);
        var tipo = NormalizarTipo(request.Tipo);

        await ValidarCategoriaDeLaCadenaAsync(request.CategoriaId, cadenaId);

        if (tipo == "COMBO")
            await ValidarComponentesAsync(cadenaId, request.Componentes);
        else if (request.Componentes is { Count: > 0 })
            throw new ValidacionNegocioException("Solo un COMBO puede tener componentes.");

        var id = await itemRepositorio.CrearAsync(cadenaId, request.CategoriaId, tipo,
            request.Nombre.Trim(), request.Descripcion, request.Precio, request.ImagenUrl, request.Disponible);

        if (tipo == "COMBO")
        {
            foreach (var componente in request.Componentes!)
                await itemRepositorio.AsignarComponenteComboAsync(id, componente.ProductoId, componente.Cantidad);
        }

        return ADto(await itemRepositorio.ObtenerPorIdAsync(id)
            ?? throw new RecursoNoEncontradoException("El ítem creado no se pudo recuperar."));
    }

    public async Task<ItemDto> EditarItemAsync(int id, EditarItemRequest request)
    {
        var item = await ObtenerItemExistenteAsync(id);
        ValidarNombre(request.Nombre);
        ValidarPrecio(request.Precio);
        await ValidarCategoriaDeLaCadenaAsync(request.CategoriaId, item.CadenaId);

        if (request.Componentes is not null)
        {
            if (item.Tipo != "COMBO")
                throw new ValidacionNegocioException("Solo un COMBO puede tener componentes.");
            await ValidarComponentesAsync(item.CadenaId, request.Componentes);
        }

        await itemRepositorio.EditarAsync(id, request.CategoriaId, request.Nombre.Trim(),
            request.Descripcion, request.Precio, request.ImagenUrl, request.Disponible);

        if (request.Componentes is not null)
        {
            await itemRepositorio.ReemplazarComponentesComboAsync(
                id,
                request.Componentes.Select(c => new ComponenteComboInput(c.ProductoId, c.Cantidad)).ToList());
        }

        return ADto(await itemRepositorio.ObtenerPorIdAsync(id)
            ?? throw new RecursoNoEncontradoException("El ítem editado no se pudo recuperar."));
    }

    // ---------- Validaciones y mapeos ----------

    private async Task<Cadena> ObtenerCadenaExistenteAsync(int cadenaId)
        => await cadenaRepositorio.ObtenerPorIdAsync(cadenaId)
           ?? throw new RecursoNoEncontradoException("La cadena indicada no existe.");

    private async Task<Categoria> ObtenerCategoriaExistenteAsync(int categoriaId)
        => await categoriaRepositorio.ObtenerPorIdAsync(categoriaId)
           ?? throw new RecursoNoEncontradoException("La categoría indicada no existe.");

    private async Task<Item> ObtenerItemExistenteAsync(int itemId)
        => await itemRepositorio.ObtenerPorIdAsync(itemId)
           ?? throw new RecursoNoEncontradoException("El ítem indicado no existe.");

    private async Task ValidarCategoriaDeLaCadenaAsync(int categoriaId, int cadenaId)
    {
        var categoria = await ObtenerCategoriaExistenteAsync(categoriaId);
        if (categoria.CadenaId != cadenaId)
            throw new ValidacionNegocioException("La categoría no pertenece a la cadena indicada.");
    }

    /// <summary>Todo componente debe existir, ser PRODUCTO y de la misma cadena que el combo.</summary>
    private async Task ValidarComponentesAsync(int cadenaId, IReadOnlyList<ComponenteRequest>? componentes)
    {
        if (componentes is null || componentes.Count == 0)
            throw new ValidacionNegocioException("Un combo debe tener al menos un componente.");

        foreach (var componente in componentes)
        {
            if (componente.Cantidad <= 0)
                throw new ValidacionNegocioException("La cantidad de un componente debe ser positiva.");

            var producto = await itemRepositorio.ObtenerPorIdAsync(componente.ProductoId)
                ?? throw new ValidacionNegocioException(
                    $"El componente de ítem {componente.ProductoId} no existe.");

            if (producto.Tipo != "PRODUCTO")
                throw new ValidacionNegocioException("Los componentes de un combo deben ser PRODUCTO.");

            if (producto.CadenaId != cadenaId)
                throw new ValidacionNegocioException(
                    "Los componentes del combo deben pertenecer a la misma cadena.");
        }
    }

    private static void ValidarNombre(string? nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ValidacionNegocioException("El nombre es obligatorio.");
    }

    private static void ValidarPrecio(decimal precio)
    {
        if (precio <= 0)
            throw new ValidacionNegocioException("El precio debe ser mayor que cero.");
    }

    private static string NormalizarTipo(string? tipo)
    {
        var normalizado = tipo?.Trim().ToUpperInvariant();
        if (normalizado is not ("PRODUCTO" or "COMBO"))
            throw new ValidacionNegocioException("El tipo debe ser PRODUCTO o COMBO.");
        return normalizado;
    }

    private static CadenaDto ADto(Cadena c) => new(c.Id, c.Nombre, c.Descripcion, c.Activa);

    private static CategoriaDto ADto(Categoria c)
        => new(c.Id, c.CadenaId, c.CadenaNombre, c.Nombre, c.Activa);

    private static ItemDto ADto(Item i) => new(
        i.Id, i.CadenaId, i.CadenaNombre, i.CategoriaId, i.CategoriaNombre,
        i.Tipo, i.Nombre, i.Descripcion, i.Precio, i.ImagenUrl, i.Disponible);
}
