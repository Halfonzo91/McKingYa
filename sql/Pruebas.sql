-- ==========================================================
-- McKingYa - Pruebas / verificación de la base de datos
-- Ejecutar DESPUÉS de: 00_CrearBDyUsuario.sql, ddl.sql,
-- Procedimientos.sql, Vistas.sql y Datos.sql
-- OJO: la sección 1 registra un pedido real (queda guardado).
-- Si se corre el script varias veces, se crea un pedido nuevo
-- cada vez. Para limpiar: borrar de pedido_lineas y pedidos.
-- ==========================================================

USE `5bd_McKingYa`;

-- ----------------------------------------------------------
-- 1. Registro de pedido vía procedimiento (camino feliz)
--    2x Papas Fritas Grandes (3600) + 1x Combo Big Mac (12500)
--    Total esperado: 19700.00
-- ----------------------------------------------------------
CALL sp_registrar_pedido(
    1,                                                                      -- cliente_id (Juan Pérez)
    1,                                                                      -- cadena_id (McDonald's)
    '[{"itemId": 6, "cantidad": 2}, {"itemId": 4, "cantidad": 1}]',
    @pedido_id,
    @total
);
SELECT @pedido_id AS pedido_id, @total AS total_esperado_19700;

-- Ver el detalle del pedido recién creado
SELECT * FROM v_detalle_pedido WHERE pedido_id = @pedido_id;

-- ----------------------------------------------------------
-- 2. Lecturas desde las vistas
-- ----------------------------------------------------------
SELECT * FROM v_cadenas_activas;
SELECT * FROM v_items_disponibles WHERE cadena_id = 1 ORDER BY nombre;
SELECT * FROM v_combos_componentes WHERE combo_id = 4;
SELECT * FROM v_pedidos ORDER BY id;
SELECT * FROM v_detalle_pedido WHERE pedido_id = 1;

-- ----------------------------------------------------------
-- 3. Casos que deben RECHAZARSE (correrlos de a uno, a mano:
--    el cliente mysql se detiene en el primer error).
--    En todos, sp_registrar_pedido hace ROLLBACK: no debe
--    quedar ni encabezado ni líneas (verificar con el SELECT
--    de conteo de la sección 4 antes y después).
--
--    a) Cliente inactivo (id 3):
--       CALL sp_registrar_pedido(3, 1, '[{"itemId":6,"cantidad":1}]', @p, @t);
--    b) Ítem no disponible (McFlurry, id 17):
--       CALL sp_registrar_pedido(1, 1, '[{"itemId":17,"cantidad":1}]', @p, @t);
--    c) Ítem de otra cadena (Whopper id 7 es de Burger King, cadena 2):
--       CALL sp_registrar_pedido(1, 1, '[{"itemId":7,"cantidad":1}]', @p, @t);
--    d) Carrito vacío:
--       CALL sp_registrar_pedido(1, 1, '[]', @p, @t);
--    e) Combo con componente de otra cadena (debe fallar el trigger/SP):
--       CALL sp_asignar_componente_combo(4, 7, 1);
--    f) Ítem inexistente al asignar componente:
--       CALL sp_asignar_componente_combo(999, 1, 1);
-- ----------------------------------------------------------

-- ----------------------------------------------------------
-- 4. Conteos finales de control
-- ----------------------------------------------------------
SELECT
    (SELECT COUNT(*) FROM clientes)          AS clientes,
    (SELECT COUNT(*) FROM cadenas)           AS cadenas,
    (SELECT COUNT(*) FROM categorias)        AS categorias,
    (SELECT COUNT(*) FROM items)             AS items_totales,
    (SELECT COUNT(*) FROM v_items_disponibles) AS items_disponibles,
    (SELECT COUNT(*) FROM combo_componentes) AS componentes_combo,
    (SELECT COUNT(*) FROM pedidos)           AS pedidos,
    (SELECT COUNT(*) FROM pedido_lineas)     AS pedido_lineas;

-- El total de cada pedido debe coincidir con la suma de sus líneas:
SELECT p.id, p.total,
       COALESCE(SUM(pl.cantidad * pl.precio_unitario), 0) AS suma_lineas,
       CASE WHEN p.total = COALESCE(SUM(pl.cantidad * pl.precio_unitario), 0)
            THEN 'OK' ELSE 'DIFERENCIA' END AS verificacion
FROM pedidos p
LEFT JOIN pedido_lineas pl ON pl.pedido_id = p.id
GROUP BY p.id, p.total
ORDER BY p.id;
