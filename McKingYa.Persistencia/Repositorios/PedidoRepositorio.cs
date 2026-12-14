using System.Data;
using System.Text.Json;
using Dapper;
using McKingYa.Persistencia.Modelos;

namespace McKingYa.Persistencia.Repositorios;

public interface IPedidoRepositorio
{
    /// <summary>
    /// Registra el pedido llamando a sp_registrar_pedido. La transacción es
    /// responsabilidad del procedimiento (ver RepositorioBase): guarda
    /// encabezado y líneas de forma atómica. Si un ítem es inválido, MySQL
    /// hace rollback y lanza MySqlException (SQLSTATE 45000).
    /// </summary>
    Task<ResultadoRegistroPedido> RegistrarAsync(int clienteId, int cadenaId, IReadOnlyList<PedidoItem> items);

    /// <summary>Historial de pedidos de un cliente (vista v_pedidos), más recientes primero.</summary>
    Task<IReadOnlyList<Pedido>> ObtenerPorClienteAsync(int clienteId);

    Task<Pedido?> ObtenerPorIdAsync(int id);

    /// <summary>Detalle por número de pedido: encabezado + líneas con precio histórico.</summary>
    Task<PedidoDetalle?> ObtenerDetalleAsync(int pedidoId);
}

public class PedidoRepositorio(string connectionString) : RepositorioBase(connectionString), IPedidoRepositorio
{
    private const string ColumnasPedido =
        "id, cliente_id, cliente_nombre, cliente_email, cadena_id, cadena_nombre, fecha_creacion, estado, total";

    public async Task<ResultadoRegistroPedido> RegistrarAsync(
        int clienteId, int cadenaId, IReadOnlyList<PedidoItem> items)
    {
        // sp_registrar_pedido espera un JSON: [{"itemId": 6, "cantidad": 2}, ...]
        var itemsJson = JsonSerializer.Serialize(
            items.Select(i => new { itemId = i.ItemId, cantidad = i.Cantidad }));

        var parametros = new DynamicParameters();
        parametros.Add("p_cliente_id", clienteId);
        parametros.Add("p_cadena_id", cadenaId);
        parametros.Add("p_items_json", itemsJson);
        parametros.Add("p_pedido_id", dbType: DbType.Int32, direction: ParameterDirection.Output);
        parametros.Add("p_total", dbType: DbType.Decimal, direction: ParameterDirection.Output);

        using var conexion = CrearConexion();
        await conexion.ExecuteAsync("sp_registrar_pedido", parametros, commandType: CommandType.StoredProcedure);

        return new ResultadoRegistroPedido(
            parametros.Get<int>("p_pedido_id"),
            parametros.Get<decimal>("p_total"));
    }

    public async Task<IReadOnlyList<Pedido>> ObtenerPorClienteAsync(int clienteId)
    {
        using var conexion = CrearConexion();
        var filas = await conexion.QueryAsync<Pedido>(
            $"SELECT {ColumnasPedido} FROM v_pedidos WHERE cliente_id = @ClienteId " +
            "ORDER BY fecha_creacion DESC, id DESC",
            new { ClienteId = clienteId });
        return filas.ToList();
    }

    public async Task<Pedido?> ObtenerPorIdAsync(int id)
    {
        using var conexion = CrearConexion();
        return await conexion.QueryFirstOrDefaultAsync<Pedido>(
            $"SELECT {ColumnasPedido} FROM v_pedidos WHERE id = @Id",
            new { Id = id });
    }

    public async Task<PedidoDetalle?> ObtenerDetalleAsync(int pedidoId)
    {
        var pedido = await ObtenerPorIdAsync(pedidoId);
        if (pedido is null)
            return null;

        using var conexion = CrearConexion();
        var lineas = await conexion.QueryAsync<PedidoLinea>(
            "SELECT linea_id, pedido_id, item_id, item_nombre, item_tipo, cantidad, " +
            "precio_unitario, subtotal_linea FROM v_detalle_pedido " +
            "WHERE pedido_id = @PedidoId ORDER BY linea_id",
            new { PedidoId = pedidoId });

        return new PedidoDetalle { Pedido = pedido, Lineas = lineas.ToList() };
    }
}
