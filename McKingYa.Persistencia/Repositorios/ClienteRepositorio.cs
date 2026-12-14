using Dapper;
using McKingYa.Persistencia.Modelos;

namespace McKingYa.Persistencia.Repositorios;

public interface IClienteRepositorio
{
    Task<bool> ExisteAsync(int id);
    Task<Cliente?> ObtenerPorIdAsync(int id);
    Task<IReadOnlyList<Cliente>> ListarAsync();
    Task<int> CrearAsync(string nombre, string email);
}

public class ClienteRepositorio(string connectionString) : RepositorioBase(connectionString), IClienteRepositorio
{
    public async Task<bool> ExisteAsync(int id)
    {
        using var conexion = CrearConexion();
        return await conexion.ExecuteScalarAsync<bool>(
            "SELECT COUNT(*) > 0 FROM clientes WHERE id = @Id",
            new { Id = id });
    }

    public async Task<Cliente?> ObtenerPorIdAsync(int id)
    {
        using var conexion = CrearConexion();
        return await conexion.QueryFirstOrDefaultAsync<Cliente>(
            "SELECT id, nombre, email, activo FROM clientes WHERE id = @Id",
            new { Id = id });
    }

    public async Task<IReadOnlyList<Cliente>> ListarAsync()
    {
        using var conexion = CrearConexion();
        var filas = await conexion.QueryAsync<Cliente>(
            "SELECT id, nombre, email, activo FROM clientes ORDER BY nombre");
        return filas.ToList();
    }

    // No hay procedimiento de alta de clientes en la Etapa 1: INSERT parametrizado.
    public async Task<int> CrearAsync(string nombre, string email)
    {
        using var conexion = CrearConexion();
        return await conexion.ExecuteScalarAsync<int>(
            "INSERT INTO clientes (nombre, email, activo) VALUES (@Nombre, @Email, 1); " +
            "SELECT LAST_INSERT_ID();",
            new { Nombre = nombre, Email = email });
    }
}
