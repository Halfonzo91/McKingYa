using System.Data;
using Dapper;
using McKingYa.Persistencia.Modelos;

namespace McKingYa.Persistencia.Repositorios;

public interface ICadenaRepositorio
{
    /// <summary>Cadenas activas (vista v_cadenas_activas).</summary>
    Task<IReadOnlyList<Cadena>> ListarActivasAsync();

    /// <summary>Todas las cadenas, incluidas las inactivas (consulta de administración).</summary>
    Task<IReadOnlyList<Cadena>> ListarTodasAsync();

    Task<Cadena?> ObtenerPorIdAsync(int id);
    Task<int> CrearAsync(string nombre, string? descripcion);
    Task EditarAsync(int id, string nombre, string? descripcion, bool activa);
}

public class CadenaRepositorio(string connectionString) : RepositorioBase(connectionString), ICadenaRepositorio
{
    public async Task<IReadOnlyList<Cadena>> ListarActivasAsync()
    {
        using var conexion = CrearConexion();
        var filas = await conexion.QueryAsync<Cadena>(
            "SELECT id, nombre, descripcion, activa FROM v_cadenas_activas ORDER BY nombre");
        return filas.ToList();
    }

    public async Task<IReadOnlyList<Cadena>> ListarTodasAsync()
    {
        using var conexion = CrearConexion();
        var filas = await conexion.QueryAsync<Cadena>(
            "SELECT id, nombre, descripcion, activa FROM cadenas ORDER BY nombre");
        return filas.ToList();
    }

    public async Task<Cadena?> ObtenerPorIdAsync(int id)
    {
        using var conexion = CrearConexion();
        return await conexion.QueryFirstOrDefaultAsync<Cadena>(
            "SELECT id, nombre, descripcion, activa FROM cadenas WHERE id = @Id",
            new { Id = id });
    }

    public async Task<int> CrearAsync(string nombre, string? descripcion)
    {
        var parametros = new DynamicParameters();
        parametros.Add("p_nombre", nombre);
        parametros.Add("p_descripcion", descripcion);
        parametros.Add("p_id", dbType: DbType.Int32, direction: ParameterDirection.Output);

        using var conexion = CrearConexion();
        await conexion.ExecuteAsync("sp_crear_cadena", parametros, commandType: CommandType.StoredProcedure);
        return parametros.Get<int>("p_id");
    }

    public async Task EditarAsync(int id, string nombre, string? descripcion, bool activa)
    {
        using var conexion = CrearConexion();
        await conexion.ExecuteAsync(
            "sp_editar_cadena",
            new { p_id = id, p_nombre = nombre, p_descripcion = descripcion, p_activa = activa },
            commandType: CommandType.StoredProcedure);
    }
}
