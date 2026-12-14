using McKingYa.Persistencia.Modelos;
using McKingYa.Persistencia.Repositorios;
using MySqlConnector;

namespace McKingYa.Persistencia.Tests;

/// <summary>
/// Pruebas de integración de la Etapa 2 contra MySQL real.
/// Requieren la base creada y sembrada con los scripts de la Etapa 1
/// (sql/00_CrearBDyUsuario.sql, ddl.sql, Procedimientos.sql, Vistas.sql, Datos.sql).
/// Cadena de conexión: variable de entorno MCKINGYA_CONNECTION_STRING;
/// si no está definida, se usa la de desarrollo local de appsettings.json.
/// Ejecutar con: dotnet test
/// Nota: las pruebas escriben datos (quedan pedidos/cadenas de prueba en la BD).
/// </summary>
public class RepositoriosMySqlTests
{
    private static readonly string ConnectionString =
        Environment.GetEnvironmentVariable("MCKINGYA_CONNECTION_STRING")
        ?? "Server=localhost;Port=3306;Database=5bd_McKingYa;Uid=5to_agbd;Pwd=Trigg3rs!;";

    private static string SufijoUnico() => Guid.NewGuid().ToString("N")[..8];

    [Fact]
    public async Task ListarCadenasActivas_IncluyeLasCadenasSembradas()
    {
        var repo = new CadenaRepositorio(ConnectionString);

        var activas = await repo.ListarActivasAsync();

        Assert.Contains(activas, c => c.Nombre.Contains("McDonald"));
        Assert.All(activas, c => Assert.True(c.Activa));
    }

    [Fact]
    public async Task Cliente_ExistePorId()
    {
        var repo = new ClienteRepositorio(ConnectionString);

        Assert.True(await repo.ExisteAsync(1));
        Assert.False(await repo.ExisteAsync(999_999));
    }

    [Fact]
    public async Task Menu_BusquedaPorNombreYFiltroPorCategoria()
    {
        var repo = new ItemRepositorio(ConnectionString);

        var porNombre = await repo.ListarMenuAsync(cadenaId: 1, busqueda: "Big");
        Assert.Contains(porNombre, i => i.Nombre == "Big Mac");
        Assert.Contains(porNombre, i => i.Nombre == "Combo Big Mac");

        var porCategoria = await repo.ListarMenuAsync(cadenaId: 1, categoriaId: 4); // Bebidas McDonald's
        Assert.NotEmpty(porCategoria);
        Assert.All(porCategoria, i => Assert.Equal(4, i.CategoriaId));
    }

    [Fact]
    public async Task CrearYEditar_CadenaCategoriaProductoYCombo()
    {
        var sufijo = SufijoUnico();
        var cadenas = new CadenaRepositorio(ConnectionString);
        var categorias = new CategoriaRepositorio(ConnectionString);
        var items = new ItemRepositorio(ConnectionString);

        // Cadena + categoría de prueba
        var cadenaId = await cadenas.CrearAsync($"Cadena Test {sufijo}", "creada por la prueba");
        var categoriaId = await categorias.CrearAsync(cadenaId, $"Categoría Test {sufijo}");

        // Producto y combo en esa cadena
        var productoId = await items.CrearAsync(cadenaId, categoriaId, "PRODUCTO",
            $"Producto Test {sufijo}", "desc", 1000m, null, true);
        var comboId = await items.CrearAsync(cadenaId, categoriaId, "COMBO",
            $"Combo Test {sufijo}", "desc", 2500m, null, true);

        await items.AsignarComponenteComboAsync(comboId, productoId, 1);
        var componentes = await items.ListarComponentesComboAsync(comboId);
        Assert.Single(componentes);
        Assert.Equal(1, componentes[0].Cantidad);

        // Reemplazo transaccional de componentes (cantidad 1 -> 3)
        await items.ReemplazarComponentesComboAsync(comboId,
            [new ComponenteComboInput(productoId, 3)]);
        componentes = await items.ListarComponentesComboAsync(comboId);
        Assert.Equal(3, componentes[0].Cantidad);
        Assert.Equal(3000m, componentes[0].SubtotalComponente);

        // Edición de ítem: precio y disponibilidad
        await items.EditarAsync(productoId, categoriaId, $"Producto Editado {sufijo}",
            "desc2", 1234m, null, false);
        var editado = await items.ObtenerPorIdAsync(productoId);
        Assert.NotNull(editado);
        Assert.Equal(1234m, editado.Precio);
        Assert.False(editado.Disponible);

        // La consulta de administración sí muestra el ítem no disponible;
        // el menú para pedidos no.
        var admin = await items.ListarPorCadenaAdminAsync(cadenaId);
        Assert.Contains(admin, i => i.Id == productoId && !i.Disponible);
        var menu = await items.ListarMenuAsync(cadenaId);
        Assert.DoesNotContain(menu, i => i.Id == productoId);

        // Edición de cadena: al desactivarla sale de activas pero queda en "todas".
        await cadenas.EditarAsync(cadenaId, $"Cadena Test {sufijo}", "editada", false);
        Assert.DoesNotContain(await cadenas.ListarActivasAsync(), c => c.Id == cadenaId);
        Assert.Contains(await cadenas.ListarTodasAsync(), c => c.Id == cadenaId);
    }

    [Fact]
    public async Task RegistrarPedidoValido_GuardaEncabezadoYLineas()
    {
        var pedidos = new PedidoRepositorio(ConnectionString);

        // 2x Papas Fritas Grandes (3600) + 1x Combo Big Mac (12500) = 19700
        var resultado = await pedidos.RegistrarAsync(clienteId: 1, cadenaId: 1,
            [new PedidoItem(ItemId: 6, Cantidad: 2), new PedidoItem(ItemId: 4, Cantidad: 1)]);

        Assert.True(resultado.PedidoId > 0);
        Assert.Equal(19700m, resultado.Total);

        var detalle = await pedidos.ObtenerDetalleAsync(resultado.PedidoId);
        Assert.NotNull(detalle);
        Assert.Equal(2, detalle.Lineas.Count);
        Assert.Equal(resultado.Total, detalle.Lineas.Sum(l => l.SubtotalLinea));

        var historial = await pedidos.ObtenerPorClienteAsync(clienteId: 1);
        Assert.Contains(historial, p => p.Id == resultado.PedidoId);
    }

    [Fact]
    public async Task RegistrarPedidoInvalido_RollbackSinFilasParciales()
    {
        var pedidos = new PedidoRepositorio(ConnectionString);
        var cantidadAntes = (await pedidos.ObtenerPorClienteAsync(clienteId: 1)).Count;

        // Línea válida (Papas, id 6) + línea inválida (McFlurry, id 17, no disponible):
        // el procedimiento debe hacer rollback completo.
        var ex = await Assert.ThrowsAsync<MySqlException>(() =>
            pedidos.RegistrarAsync(clienteId: 1, cadenaId: 1,
                [new PedidoItem(ItemId: 6, Cantidad: 1), new PedidoItem(ItemId: 17, Cantidad: 1)]));
        Assert.Equal("45000", ex.SqlState);

        // Otra "conexión" (un repo nuevo) comprueba que no quedó ninguna fila del intento.
        var pedidos2 = new PedidoRepositorio(ConnectionString);
        var cantidadDespues = (await pedidos2.ObtenerPorClienteAsync(clienteId: 1)).Count;
        Assert.Equal(cantidadAntes, cantidadDespues);
    }
}
