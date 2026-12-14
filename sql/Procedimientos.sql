-- ==========================================================
-- McKingYa - Procedimientos almacenados (MySQL 8.x / 8.4 LTS)
-- Ejecutar después de ddl.sql. Requiere haber seleccionado la BD:
--   USE `5bd_McKingYa`;
-- La capa McKingYa.Persistencia (Dapper) los invoca por nombre.
-- ==========================================================

USE `5bd_McKingYa`;

DELIMITER //

-- ==========================================================
-- RUTINAS DE CATÁLOGO
-- ==========================================================

DROP PROCEDURE IF EXISTS sp_crear_cadena//
CREATE PROCEDURE sp_crear_cadena(
    IN p_nombre VARCHAR(100),
    IN p_descripcion VARCHAR(255),
    OUT p_id INT
)
BEGIN
    INSERT INTO cadenas (nombre, descripcion, activa)
    VALUES (p_nombre, p_descripcion, 1);
    SET p_id = LAST_INSERT_ID();
END//

DROP PROCEDURE IF EXISTS sp_editar_cadena//
CREATE PROCEDURE sp_editar_cadena(
    IN p_id INT,
    IN p_nombre VARCHAR(100),
    IN p_descripcion VARCHAR(255),
    IN p_activa TINYINT(1)
)
BEGIN
    IF NOT EXISTS (SELECT 1 FROM cadenas WHERE id = p_id) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'La cadena indicada no existe.';
    END IF;

    UPDATE cadenas
    SET nombre = p_nombre,
        descripcion = p_descripcion,
        activa = p_activa
    WHERE id = p_id;
END//

DROP PROCEDURE IF EXISTS sp_crear_categoria//
CREATE PROCEDURE sp_crear_categoria(
    IN p_cadena_id INT,
    IN p_nombre VARCHAR(100),
    OUT p_id INT
)
BEGIN
    IF NOT EXISTS (SELECT 1 FROM cadenas WHERE id = p_cadena_id) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'La cadena indicada no existe.';
    END IF;

    INSERT INTO categorias (cadena_id, nombre, activa)
    VALUES (p_cadena_id, p_nombre, 1);
    SET p_id = LAST_INSERT_ID();
END//

DROP PROCEDURE IF EXISTS sp_editar_categoria//
CREATE PROCEDURE sp_editar_categoria(
    IN p_id INT,
    IN p_nombre VARCHAR(100),
    IN p_activa TINYINT(1)
)
BEGIN
    IF NOT EXISTS (SELECT 1 FROM categorias WHERE id = p_id) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'La categoría indicada no existe.';
    END IF;

    UPDATE categorias
    SET nombre = p_nombre,
        activa = p_activa
    WHERE id = p_id;
END//

DROP PROCEDURE IF EXISTS sp_crear_item//
CREATE PROCEDURE sp_crear_item(
    IN p_cadena_id INT,
    IN p_categoria_id INT,
    IN p_tipo VARCHAR(10),
    IN p_nombre VARCHAR(120),
    IN p_descripcion VARCHAR(255),
    IN p_precio DECIMAL(10, 2),
    IN p_imagen_url VARCHAR(500),
    IN p_disponible TINYINT(1),
    OUT p_id INT
)
BEGIN
    -- Validar que la categoría pertenezca a la misma cadena
    -- (la FK compuesta de items también lo garantiza; esto da un error legible).
    IF NOT EXISTS (
        SELECT 1 FROM categorias
        WHERE id = p_categoria_id AND cadena_id = p_cadena_id
    ) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'La categoría no pertenece a la cadena indicada.';
    END IF;

    INSERT INTO items (cadena_id, categoria_id, tipo, nombre, descripcion, precio, imagen_url, disponible)
    VALUES (p_cadena_id, p_categoria_id, p_tipo, p_nombre, p_descripcion, p_precio, p_imagen_url, p_disponible);

    SET p_id = LAST_INSERT_ID();
END//

DROP PROCEDURE IF EXISTS sp_editar_item//
CREATE PROCEDURE sp_editar_item(
    IN p_id INT,
    IN p_categoria_id INT,
    IN p_nombre VARCHAR(120),
    IN p_descripcion VARCHAR(255),
    IN p_precio DECIMAL(10, 2),
    IN p_imagen_url VARCHAR(500),
    IN p_disponible TINYINT(1)
)
BEGIN
    DECLARE v_cadena_id INT DEFAULT NULL;

    -- Se verifica la existencia ANTES del SELECT ... INTO:
    -- sin filas, SELECT INTO deja la variable en NULL y genera warning 1329.
    IF NOT EXISTS (SELECT 1 FROM items WHERE id = p_id) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'El ítem indicado no existe.';
    END IF;

    SELECT cadena_id INTO v_cadena_id FROM items WHERE id = p_id;

    IF NOT EXISTS (
        SELECT 1 FROM categorias
        WHERE id = p_categoria_id AND cadena_id = v_cadena_id
    ) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'La categoría no pertenece a la cadena del ítem.';
    END IF;

    UPDATE items
    SET categoria_id = p_categoria_id,
        nombre = p_nombre,
        descripcion = p_descripcion,
        precio = p_precio,
        imagen_url = p_imagen_url,
        disponible = p_disponible
    WHERE id = p_id;
END//

DROP PROCEDURE IF EXISTS sp_asignar_componente_combo//
CREATE PROCEDURE sp_asignar_componente_combo(
    IN p_combo_id INT,
    IN p_producto_id INT,
    IN p_cantidad INT
)
BEGIN
    DECLARE v_cadena_combo INT DEFAULT NULL;
    DECLARE v_cadena_prod INT DEFAULT NULL;
    DECLARE v_tipo_combo VARCHAR(10) DEFAULT NULL;
    DECLARE v_tipo_prod VARCHAR(10) DEFAULT NULL;

    -- Existencia primero: si un ítem no existe, las variables quedan NULL
    -- y las comparaciones de abajo darían NULL (ni verdadero ni falso).
    IF NOT EXISTS (SELECT 1 FROM items WHERE id = p_combo_id)
       OR NOT EXISTS (SELECT 1 FROM items WHERE id = p_producto_id) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'El combo o el producto indicado no existe.';
    END IF;

    IF p_cantidad IS NULL OR p_cantidad <= 0 THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'La cantidad del componente debe ser mayor que cero.';
    END IF;

    SELECT cadena_id, tipo INTO v_cadena_combo, v_tipo_combo FROM items WHERE id = p_combo_id;
    SELECT cadena_id, tipo INTO v_cadena_prod, v_tipo_prod FROM items WHERE id = p_producto_id;

    IF v_tipo_combo <> 'COMBO' OR v_tipo_prod <> 'PRODUCTO' THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Tipos inválidos: el destino debe ser COMBO y el componente PRODUCTO.';
    END IF;

    IF v_cadena_combo <> v_cadena_prod THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'El combo y el producto deben pertenecer a la misma cadena.';
    END IF;

    INSERT INTO combo_componentes (combo_id, producto_id, cantidad)
    VALUES (p_combo_id, p_producto_id, p_cantidad)
    ON DUPLICATE KEY UPDATE cantidad = p_cantidad;
END//

-- ==========================================================
-- REGISTRO TRANSACCIONAL DE PEDIDO (ATÓMICO)
-- Recibe p_items_json con formato: [{"itemId": 6, "cantidad": 2}, {"itemId": 4, "cantidad": 1}]
-- Valida cliente/cadena activos, ítems disponibles de esa cadena y calcula
-- el total con los precios vigentes en MySQL. Si algo falla, ROLLBACK total:
-- no queda ni el encabezado ni ninguna línea.
-- ==========================================================

DROP PROCEDURE IF EXISTS sp_registrar_pedido//
CREATE PROCEDURE sp_registrar_pedido(
    IN p_cliente_id INT,
    IN p_cadena_id INT,
    IN p_items_json JSON,
    OUT p_pedido_id INT,
    OUT p_total DECIMAL(10, 2)
)
BEGIN
    DECLARE v_cant_solicitados INT DEFAULT 0;
    DECLARE v_cant_validos INT DEFAULT 0;

    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        RESIGNAL;
    END;

    START TRANSACTION;

    -- 1. Validar cliente activo
    IF NOT EXISTS (SELECT 1 FROM clientes WHERE id = p_cliente_id AND activo = 1) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'El cliente indicado no existe o está inactivo.';
    END IF;

    -- 2. Validar cadena activa
    IF NOT EXISTS (SELECT 1 FROM cadenas WHERE id = p_cadena_id AND activa = 1) THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'La cadena indicada no existe o está inactiva.';
    END IF;

    -- 3. Validar que el carrito no esté vacío
    IF p_items_json IS NULL OR JSON_LENGTH(p_items_json) = 0 THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'El pedido debe contener al menos un ítem.';
    END IF;

    -- 4. Contar ítems distintos solicitados vs ítems válidos de esa misma cadena y disponibles
    SELECT COUNT(DISTINCT jt.item_id)
    INTO v_cant_solicitados
    FROM JSON_TABLE(
        p_items_json,
        '$[*]' COLUMNS (
            item_id INT PATH '$.itemId',
            cantidad INT PATH '$.cantidad'
        )
    ) AS jt
    WHERE jt.cantidad > 0;

    SELECT COUNT(*)
    INTO v_cant_validos
    FROM (
        SELECT jt.item_id
        FROM JSON_TABLE(
            p_items_json,
            '$[*]' COLUMNS (
                item_id INT PATH '$.itemId',
                cantidad INT PATH '$.cantidad'
            )
        ) AS jt
        WHERE jt.cantidad > 0
        GROUP BY jt.item_id
    ) req
    INNER JOIN items i ON i.id = req.item_id
    WHERE i.cadena_id = p_cadena_id
      AND i.disponible = 1;

    IF v_cant_solicitados = 0 OR v_cant_solicitados <> v_cant_validos THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Uno o más ítems no existen, no están disponibles, tienen cantidad inválida o pertenecen a otra cadena.';
    END IF;

    -- 5. Calcular el total con precios vigentes en MySQL
    SELECT SUM(req.cantidad_total * i.precio)
    INTO p_total
    FROM (
        SELECT jt.item_id, SUM(jt.cantidad) AS cantidad_total
        FROM JSON_TABLE(
            p_items_json,
            '$[*]' COLUMNS (
                item_id INT PATH '$.itemId',
                cantidad INT PATH '$.cantidad'
            )
        ) AS jt
        GROUP BY jt.item_id
    ) req
    INNER JOIN items i ON i.id = req.item_id;

    -- 6. Insertar encabezado del pedido
    INSERT INTO pedidos (cliente_id, cadena_id, fecha_creacion, estado, total)
    VALUES (p_cliente_id, p_cadena_id, NOW(), 'CONFIRMADO', p_total);

    SET p_pedido_id = LAST_INSERT_ID();

    -- 7. Insertar líneas congelando el precio unitario vigente (precio histórico)
    INSERT INTO pedido_lineas (pedido_id, item_id, cantidad, precio_unitario)
    SELECT p_pedido_id, req.item_id, req.cantidad_total, i.precio
    FROM (
        SELECT jt.item_id, SUM(jt.cantidad) AS cantidad_total
        FROM JSON_TABLE(
            p_items_json,
            '$[*]' COLUMNS (
                item_id INT PATH '$.itemId',
                cantidad INT PATH '$.cantidad'
            )
        ) AS jt
        GROUP BY jt.item_id
    ) req
    INNER JOIN items i ON i.id = req.item_id;

    COMMIT;
END//

DELIMITER ;
