using System.Data;
using Dapper;
using McKingYa.Persistencia.Modelos;

namespace McKingYa.Persistencia.Repositorios;

public interface IItemRepositorio
{
    /// <summary>
    /// Menú disponible para pedidos de una cadena (vista v_items_disponibles),
    /// con búsqueda por nombre y filtro por categoría opcionales.
    /// </summary>
    Task<IReadOnlyList<Item>> ListarMenuAsync(int cadenaId, string? busqueda = null, int? categoriaId = null);

    /// <summary>Ítems de una cadena incluidos los no disponibles (consulta de administración).</summary>
    Task<IReadOnlyList<Item>> ListarPorCadenaAdminAsync(int cadenaId);

    Task<Item?> ObtenerPorIdAsync(int id);

    Task<int> CrearAsync(int cadenaId, int categoriaId, string tipo, string nombre,
        string? descripcion, decimal precio, string? imagenUrl, bool disponible);

    Task EditarAsync(int id, int categoriaId, string nombre,
        string? descripcion, decimal precio, string? imagenUrl, bool disponible);

    Task AsignarComponenteComboAsync(int comboId, int productoId, int cantidad);

    /// <summary>
    /// Reemplaza todos los componentes de un combo en una única transacción
    /// manejada por el repositorio (borra los actuales y asigna los nuevos
    /// vía sp_asignar_componente_combo). Si algo falla, ROLLBACK total.
    /// </summary>
    Task ReemplazarComponentesComboAsync(int comboId, IReadOnlyList<ComponenteComboInput> componentes);

    Task<IReadOnlyList<ComboComponente>> ListarComponentesComboAsync(int comboId);
}

public class ItemRepositorio(string connectionString) : RepositorioBase(connectionString), IItemRepositorio
{
    private const string Columnas = "id, cadena_id, cadena_nombre, categoria_id, categoria_nombre, " +
                                    "tipo, nombre, descripcion, precio, imagen_url, disponible";

    public async Task<IReadOnlyList<Item>> ListarMenuAsync(int cadenaId, string? busqueda = null, int? categoriaId = null)
    {
        var parametros = new DynamicParameters();
        parametros.Add("CadenaId", cadenaId);

        var sql = $"SELECT {Columnas} FROM v_items_disponibles WHERE cadena_id = @CadenaId";

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            parametros.Add("Busqueda", $"%{busqueda.Trim()}%");
            sql += " AND nombre LIKE @Busqueda";
        }

        if (categoriaId.HasValue)
        {
            parametros.Add("CategoriaId", categoriaId.Value);
            sql += " AND categoria_id = @CategoriaId";
        }

        sql += " ORDER BY nombre";

        using var conexion = CrearConexion();
        var filas = await conexion.QueryAsync<Item>(sql, parametros);
        return filas.ToList();
    }

    public async Task<IReadOnlyList<Item>> ListarPorCadenaAdminAsync(int cadenaId)
    {
        using var conexion = CrearConexion();
        var filas = await conexion.QueryAsync<Item>(
            "SELECT i.id, i.cadena_id, c.nombre AS cadena_nombre, i.categoria_id, " +
            "cat.nombre AS categoria_nombre, i.tipo, i.nombre, i.descripcion, i.precio, " +
            "i.imagen_url, i.disponible " +
            "FROM items i " +
            "INNER JOIN cadenas c ON c.id = i.cadena_id " +
            "INNER JOIN categorias cat ON cat.id = i.categoria_id " +
            "WHERE i.cadena_id = @CadenaId ORDER BY i.nombre",
            new { CadenaId = cadenaId });
        return filas.ToList();
    }

    public async Task<Item?> ObtenerPorIdAsync(int id)
    {
        using var conexion = CrearConexion();
        return await conexion.QueryFirstOrDefaultAsync<Item>(
            "SELECT id, cadena_id, categoria_id, tipo, nombre, descripcion, precio, imagen_url, disponible " +
            "FROM items WHERE id = @Id",
            new { Id = id });
    }

    public async Task<int> CrearAsync(int cadenaId, int categoriaId, string tipo, string nombre,
        string? descripcion, decimal precio, string? imagenUrl, bool disponible)
    {
        var parametros = new DynamicParameters();
        parametros.Add("p_cadena_id", cadenaId);
        parametros.Add("p_categoria_id", categoriaId);
        parametros.Add("p_tipo", tipo);
        parametros.Add("p_nombre", nombre);
        parametros.Add("p_descripcion", descripcion);
        parametros.Add("p_precio", precio);
        parametros.Add("p_imagen_url", imagenUrl);
        parametros.Add("p_disponible", disponible);
        parametros.Add("p_id", dbType: DbType.Int32, direction: ParameterDirection.Output);

        using var conexion = CrearConexion();
        await conexion.ExecuteAsync("sp_crear_item", parametros, commandType: CommandType.StoredProcedure);
        return parametros.Get<int>("p_id");
    }

    public async Task EditarAsync(int id, int categoriaId, string nombre,
        string? descripcion, decimal precio, string? imagenUrl, bool disponible)
    {
        using var conexion = CrearConexion();
        await conexion.ExecuteAsync(
            "sp_editar_item",
            new
            {
                p_id = id,
                p_categoria_id = categoriaId,
                p_nombre = nombre,
                p_descripcion = descripcion,
                p_precio = precio,
                p_imagen_url = imagenUrl,
                p_disponible = disponible
            },
            commandType: CommandType.StoredProcedure);
    }

    public async Task AsignarComponenteComboAsync(int comboId, int productoId, int cantidad)
    {
        using var conexion = CrearConexion();
        await conexion.ExecuteAsync(
            "sp_asignar_componente_combo",
            new { p_combo_id = comboId, p_producto_id = productoId, p_cantidad = cantidad },
            commandType: CommandType.StoredProcedure);
    }

    public async Task ReemplazarComponentesComboAsync(int comboId, IReadOnlyList<ComponenteComboInput> componentes)
    {
        using var conexion = CrearConexion();
        await conexion.OpenAsync();
        await using var transaccion = await conexion.BeginTransactionAsync();

        try
        {
            await conexion.ExecuteAsync(
                "DELETE FROM combo_componentes WHERE combo_id = @ComboId",
                new { ComboId = comboId },
                transaction: transaccion);

            foreach (var componente in componentes)
            {
                await conexion.ExecuteAsync(
                    "sp_asignar_componente_combo",
                    new
                    {
                        p_combo_id = comboId,
                        p_producto_id = componente.ProductoId,
                        p_cantidad = componente.Cantidad
                    },
                    transaction: transaccion,
                    commandType: CommandType.StoredProcedure);
            }

            await transaccion.CommitAsync();
        }
        catch
        {
            await transaccion.RollbackAsync();
            throw;
        }
    }

    public async Task<IReadOnlyList<ComboComponente>> ListarComponentesComboAsync(int comboId)
    {
        using var conexion = CrearConexion();
        var filas = await conexion.QueryAsync<ComboComponente>(
            "SELECT combo_id, combo_nombre, combo_precio, producto_id, producto_nombre, " +
            "producto_precio, cantidad, subtotal_componente " +
            "FROM v_combos_componentes WHERE combo_id = @ComboId ORDER BY producto_nombre",
            new { ComboId = comboId });
        return filas.ToList();
    }
}
