using MySqlConnector;

namespace McKingYa.Persistencia;

/// <summary>
/// Base común de los repositorios de persistencia (Etapa 2).
///
/// Responsabilidades:
/// - Centralizar el acceso a MySQL: todos los repositorios crean sus
///   conexiones desde acá (MySqlConnector). La cadena de conexión se lee
///   de la configuración en la capa que instancia los repositorios
///   (en la API: IConfiguration.GetConnectionString("DefaultConnection")).
/// - Las lecturas simples van contra tablas/vistas SQL parametrizadas.
/// - Las escrituras de catálogo y de pedidos delegan en los
///   procedimientos almacenados de la Etapa 1 (sp_crear_*, sp_editar_*,
///   sp_asignar_componente_combo, sp_registrar_pedido).
///
/// Transacción de pedidos: el único responsable del COMMIT/ROLLBACK es
/// el procedimiento sp_registrar_pedido de MySQL (hace START TRANSACTION,
/// COMMIT y, ante un error, ROLLBACK + RESIGNAL). El repositorio solo lo
/// invoca: o queda el pedido completo (encabezado + líneas) o no queda
/// ninguna fila. La única excepción es ReemplazarComponentesComboAsync,
/// donde el repositorio maneja su propia transacción.
/// </summary>
public abstract class RepositorioBase
{
    static RepositorioBase()
    {
        // Mapea columnas snake_case (cadena_id) a propiedades PascalCase (CadenaId).
        Dapper.DefaultTypeMap.MatchNamesWithUnderscores = true;
    }

    protected string ConnectionString { get; }

    protected RepositorioBase(string connectionString)
    {
        ConnectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
    }

    protected MySqlConnection CrearConexion() => new(ConnectionString);
}
