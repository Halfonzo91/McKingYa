-- ==========================================================
-- McKingYa - Vistas para lectura (MySQL 8.x / 8.4 LTS)
-- Ejecutar después de ddl.sql (y antes o después de Datos.sql).
-- La capa McKingYa.Persistencia lee desde estas vistas; las altas/ediciones
-- de catálogo y pedidos van por los procedimientos almacenados.
-- ==========================================================

USE `5bd_McKingYa`;

-- Cadenas activas, ordenadas alfabéticamente.
CREATE OR REPLACE VIEW v_cadenas_activas AS
SELECT
    c.id,
    c.nombre,
    c.descripcion,
    c.activa
FROM cadenas c
WHERE c.activa = 1;

-- Categorías activas de cadenas activas, con el nombre de la cadena.
CREATE OR REPLACE VIEW v_categorias_activas AS
SELECT
    cat.id,
    cat.cadena_id,
    c.nombre AS cadena_nombre,
    cat.nombre,
    cat.activa
FROM categorias cat
INNER JOIN cadenas c ON c.id = cat.cadena_id
WHERE c.activa = 1 AND cat.activa = 1;

-- Catálogo visible: ítems disponibles, de categoría activa y cadena activa.
CREATE OR REPLACE VIEW v_items_disponibles AS
SELECT
    i.id,
    i.cadena_id,
    c.nombre AS cadena_nombre,
    i.categoria_id,
    cat.nombre AS categoria_nombre,
    i.tipo,
    i.nombre,
    i.descripcion,
    i.precio,
    i.imagen_url,
    i.disponible
FROM items i
INNER JOIN cadenas c ON c.id = i.cadena_id
INNER JOIN categorias cat ON cat.id = i.categoria_id
WHERE c.activa = 1 AND cat.activa = 1 AND i.disponible = 1;

-- Componentes de cada combo, con datos del producto componente.
-- subtotal_componente = precio del producto x cantidad en el combo
-- (informativo: el combo se vende a su propio precio en items.precio).
CREATE OR REPLACE VIEW v_combos_componentes AS
SELECT
    cc.combo_id,
    combo.nombre AS combo_nombre,
    combo.precio AS combo_precio,
    cc.producto_id,
    prod.nombre AS producto_nombre,
    prod.precio AS producto_precio,
    cc.cantidad,
    (prod.precio * cc.cantidad) AS subtotal_componente
FROM combo_componentes cc
INNER JOIN items combo ON combo.id = cc.combo_id
INNER JOIN items prod ON prod.id = cc.producto_id;

-- Encabezado de pedidos con datos del cliente y de la cadena.
CREATE OR REPLACE VIEW v_pedidos AS
SELECT
    p.id,
    p.cliente_id,
    cl.nombre AS cliente_nombre,
    cl.email AS cliente_email,
    p.cadena_id,
    c.nombre AS cadena_nombre,
    p.fecha_creacion,
    p.estado,
    p.total
FROM pedidos p
INNER JOIN clientes cl ON cl.id = p.cliente_id
INNER JOIN cadenas c ON c.id = p.cadena_id;

-- Detalle de un pedido: líneas con el precio histórico confirmado
-- y el subtotal de la línea (cantidad x precio_unitario).
CREATE OR REPLACE VIEW v_detalle_pedido AS
SELECT
    pl.id AS linea_id,
    pl.pedido_id,
    pl.item_id,
    i.nombre AS item_nombre,
    i.tipo AS item_tipo,
    pl.cantidad,
    pl.precio_unitario,
    (pl.cantidad * pl.precio_unitario) AS subtotal_linea
FROM pedido_lineas pl
INNER JOIN items i ON i.id = pl.item_id;
