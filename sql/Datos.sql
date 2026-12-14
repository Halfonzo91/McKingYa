-- ==========================================================
-- McKingYa - Datos semilla (INSERTs de ejemplo)
-- Ejecutar DESPUÉS de ddl.sql:  mysql ... < ddl.sql < Datos.sql
-- Los ids son explícitos para que los ejemplos de Pruebas.sql
-- (p. ej. itemId 4 y 6) siempre se refieran a los mismos ítems.
-- Si se vuelve a correr, primero hay que correr ddl.sql (borra todo).
-- ==========================================================

USE `5bd_McKingYa`;

-- ----------------------------------------------------------
-- Clientes de prueba
-- El cliente 3 está inactivo a propósito: sirve para probar el
-- rechazo de sp_registrar_pedido ("El cliente indicado no existe
-- o está inactivo").
-- ----------------------------------------------------------
INSERT INTO clientes (id, nombre, email, activo) VALUES
(1, 'Juan Pérez',        'juan.perez@email.com',    1),
(2, 'María González',    'maria.gonzalez@email.com', 1),
(3, 'Sofía Ramírez',     'sofia.ramirez@email.com',  0);

-- ----------------------------------------------------------
-- Cadenas de comida rápida (marcas reales, datos de ejemplo)
-- ----------------------------------------------------------
INSERT INTO cadenas (id, nombre, descripcion, activa) VALUES
(1, 'McDonald''s', 'Hamburguesas, pollo y papas fritas', 1),
(2, 'Burger King', 'Hamburguesas a la parrilla',         1),
(3, 'Wendy''s',    'Hamburguesas cuadradas y chili',     1);

-- ----------------------------------------------------------
-- Categorías (cada cadena tiene las suyas)
-- ----------------------------------------------------------
INSERT INTO categorias (id, cadena_id, nombre, activa) VALUES
( 1, 1, 'Hamburguesas',   1),
( 2, 1, 'Pollo',          1),
( 3, 1, 'Acompañamientos', 1),
( 4, 1, 'Bebidas',        1),
( 5, 2, 'Hamburguesas',   1),
( 6, 2, 'Pollo',          1),
( 7, 2, 'Acompañamientos', 1),
( 8, 2, 'Bebidas',        1),
( 9, 3, 'Hamburguesas',   1),
(10, 3, 'Pollo',          1),
(11, 3, 'Acompañamientos', 1),
(12, 3, 'Bebidas',        1);

-- ----------------------------------------------------------
-- Catálogo: PRODUCTO individuales y COMBO
-- McDonald's: ids 1..6 (+ 17 no disponible, para pruebas)
-- Burger King: ids 7..11
-- Wendy's: ids 12..16
-- ----------------------------------------------------------
INSERT INTO items (id, cadena_id, categoria_id, tipo, nombre, descripcion, precio, imagen_url, disponible) VALUES
-- McDonald's
( 1, 1, 1, 'PRODUCTO', 'Big Mac',                   'Dos carnes, salsa especial, lechuga, queso, cebolla, pepino y pan con sésamo',  9500.00, NULL, 1),
( 2, 1, 1, 'PRODUCTO', 'Cuarto de Libra con Queso', 'Carne de un cuarto de libra, queso cheddar, cebolla y pepino',                  10500.00, NULL, 1),
( 3, 1, 2, 'PRODUCTO', 'McPollo',                   'Pollo crujiente con lechuga y mayo en pan suave',                                 7200.00, NULL, 1),
( 4, 1, 1, 'COMBO',    'Combo Big Mac',             'Big Mac + Papas Fritas Grandes + Gaseosa 500 ml',                                12500.00, NULL, 1),
( 5, 1, 4, 'PRODUCTO', 'Gaseosa Coca-Cola 500 ml',  'Vaso/botella 500 ml a elección',                                                    2600.00, NULL, 1),
( 6, 1, 3, 'PRODUCTO', 'Papas Fritas Grandes',      'Papas fritas doradas con sal',                                                      3600.00, NULL, 1),
(17, 1, 3, 'PRODUCTO', 'McFlurry Oreo',             'Helado de vainilla con trozos de galleta Oreo (sin stock: no disponible)',         4200.00, NULL, 0),
-- Burger King
( 7, 2, 5, 'PRODUCTO', 'Whopper',                   'Carne a la parrilla, tomate, lechuga, cebolla, pepino y mayonesa',                 11800.00, NULL, 1),
( 8, 2, 6, 'PRODUCTO', 'King de Pollo',             'Pollo crujiente con lechuga y mayonesa',                                            8200.00, NULL, 1),
( 9, 2, 5, 'COMBO',    'Combo Whopper',             'Whopper + Papas Fritas Grandes + Gaseosa 500 ml',                                  14800.00, NULL, 1),
(10, 2, 7, 'PRODUCTO', 'Papas Fritas Grandes',      'Papas fritas doradas con sal',                                                      3800.00, NULL, 1),
(11, 2, 8, 'PRODUCTO', 'Gaseosa Pepsi 500 ml',      'Vaso/botella 500 ml a elección',                                                    2500.00, NULL, 1),
-- Wendy's
(12, 3,  9, 'PRODUCTO', 'Dave''s Triple',           'Triple carne cuadrada, queso, tomate, lechuga y cebolla',                          13900.00, NULL, 1),
(13, 3, 10, 'PRODUCTO', 'Clásico de Pollo',         'Pollo crujiente, tomate, lechuga y mayonesa',                                       8900.00, NULL, 1),
(14, 3,  9, 'COMBO',    'Combo Dave''s Triple',     'Dave''s Triple + Papas Fritas + Gaseosa 500 ml',                                   16900.00, NULL, 1),
(15, 3, 11, 'PRODUCTO', 'Papas Fritas',             'Papas fritas doradas con sal marina',                                               3400.00, NULL, 1),
(16, 3, 12, 'PRODUCTO', 'Gaseosa 500 ml',           'Vaso/botella 500 ml a elección',                                                    2400.00, NULL, 1);

-- ----------------------------------------------------------
-- Componentes de los combos (combo_id, producto_id, cantidad)
-- ----------------------------------------------------------
INSERT INTO combo_componentes (combo_id, producto_id, cantidad) VALUES
(4, 1, 1),   -- Combo Big Mac      <- Big Mac x1
(4, 6, 1),   -- Combo Big Mac      <- Papas Fritas Grandes x1
(4, 5, 1),   -- Combo Big Mac      <- Gaseosa 500 ml x1
(9, 7, 1),   -- Combo Whopper      <- Whopper x1
(9, 10, 1),  -- Combo Whopper      <- Papas Fritas Grandes x1
(9, 11, 1),  -- Combo Whopper      <- Gaseosa Pepsi 500 ml x1
(14, 12, 1), -- Combo Dave's Triple <- Dave's Triple x1
(14, 15, 1), -- Combo Dave's Triple <- Papas Fritas x1
(14, 16, 1); -- Combo Dave's Triple <- Gaseosa 500 ml x1

-- ----------------------------------------------------------
-- Pedidos de ejemplo (insertados directo; el total es la suma
-- de cantidad x precio_unitario de sus líneas)
-- Pedido 1: 12500 + 2x3600 + 2600 = 22300
-- Pedido 2: 2x11800 + 3800        = 27400
-- ----------------------------------------------------------
INSERT INTO pedidos (id, cliente_id, cadena_id, fecha_creacion, estado, total) VALUES
(1, 1, 1, '2026-12-09 12:30:00', 'CONFIRMADO', 22300.00),
(2, 2, 2, '2026-12-10 19:45:00', 'CONFIRMADO', 27400.00);

INSERT INTO pedido_lineas (pedido_id, item_id, cantidad, precio_unitario) VALUES
(1, 4, 1, 12500.00),
(1, 6, 2,  3600.00),
(1, 5, 1,  2600.00),
(2, 7, 2, 11800.00),
(2, 10, 1, 3800.00);
