using System.Data;
using Dapper;
using McKingYa.Persistencia.Modelos;

namespace McKingYa.Persistencia.Repositorios;

public interface ICategoriaRepositorio
{
    /// <summary>Categorías activas de una cadena (vista v_categorias_activas).</summary>
    Task<IReadOnlyList<Categoria>> ListarPorCadenaAsync(int cadenaId);

    /// <summary>Todas las categorías de una cadena, incluidas las inactivas (administración).</summary>
    Task<IReadOnlyList<Categoria>> ListarTodasPorCadenaAsync(int cadenaId);

    Task<Categoria?> ObtenerPorIdAsync(int id);
    Task<int> CrearAsync(int cadenaId, string nombre);
    Task EditarAsync(int id, string nombre, bool activa);
}

public class CategoriaRepositorio(string connectionString) : RepositorioBase(connectionString), ICategoriaRepositorio
{
    public async Task<IReadOnlyList<Categoria>> ListarPorCadenaAsync(int cadenaId)
    {
        using var conexion = CrearConexion();
        var filas = await conexion.QueryAsync<Categoria>(
            "SELECT id, cadena_id, cadena_nombre, nombre, activa " +
            "FROM v_categorias_activas WHERE cadena_id = @CadenaId ORDER BY nombre",
            new { CadenaId = cadenaId });
        return filas.ToList();
    }

    public async Task<IReadOnlyList<Categoria>> ListarTodasPorCadenaAsync(int cadenaId)
    {
        using var conexion = CrearConexion();
        var filas = await conexion.QueryAsync<Categoria>(
            "SELECT cat.id, cat.cadena_id, c.nombre AS cadena_nombre, cat.nombre, cat.activa " +
            "FROM categorias cat INNER JOIN cadenas c ON c.id = cat.cadena_id " +
            "WHERE cat.cadena_id = @CadenaId ORDER BY cat.nombre",
            new { CadenaId = cadenaId });
        return filas.ToList();
    }

    public async Task<Categoria?> ObtenerPorIdAsync(int id)
    {
        using var conexion = CrearConexion();
        return await conexion.QueryFirstOrDefaultAsync<Categoria>(
            "SELECT id, cadena_id, nombre, activa FROM categorias WHERE id = @Id",
            new { Id = id });
    }

    public async Task<int> CrearAsync(int cadenaId, string nombre)
    {
        var parametros = new DynamicParameters();
        parametros.Add("p_cadena_id", cadenaId);
        parametros.Add("p_nombre", nombre);
        parametros.Add("p_id", dbType: DbType.Int32, direction: ParameterDirection.Output);

        using var conexion = CrearConexion();
        await conexion.ExecuteAsync("sp_crear_categoria", parametros, commandType: CommandType.StoredProcedure);
        return parametros.Get<int>("p_id");
    }

    public async Task EditarAsync(int id, string nombre, bool activa)
    {
        using var conexion = CrearConexion();
        await conexion.ExecuteAsync(
            "sp_editar_categoria",
            new { p_id = id, p_nombre = nombre, p_activa = activa },
            commandType: CommandType.StoredProcedure);
    }
}
