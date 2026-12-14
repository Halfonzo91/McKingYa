-- ==========================================================
-- McKingYa - DDL (estructura de la base de datos)
-- Motor: MySQL 8.x / 8.4 LTS (compatible con MariaDB 10.5+ a nivel local)
-- Orden de ejecución: 00_CrearBDyUsuario.sql -> ddl.sql
--                     -> Procedimientos.sql -> Vistas.sql -> Datos.sql
-- OJO: este script borra y recrea las tablas (DROP TABLE IF EXISTS).
-- ==========================================================

SET NAMES utf8mb4;

CREATE DATABASE IF NOT EXISTS `5bd_McKingYa`
    DEFAULT CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;
USE `5bd_McKingYa`;

SET FOREIGN_KEY_CHECKS = 0;

-- Las vistas (Vistas.sql) se eliminan antes de recrear las tablas.
DROP VIEW IF EXISTS v_detalle_pedido;
DROP VIEW IF EXISTS v_pedidos;
DROP VIEW IF EXISTS v_combos_componentes;
DROP VIEW IF EXISTS v_items_disponibles;
DROP VIEW IF EXISTS v_categorias_activas;
DROP VIEW IF EXISTS v_cadenas_activas;

DROP TABLE IF EXISTS pedido_lineas;
DROP TABLE IF EXISTS pedidos;
DROP TABLE IF EXISTS combo_componentes;
DROP TABLE IF EXISTS items;
DROP TABLE IF EXISTS categorias;
DROP TABLE IF EXISTS cadenas;
DROP TABLE IF EXISTS clientes;

SET FOREIGN_KEY_CHECKS = 1;

-- 1. Clientes de prueba
CREATE TABLE clientes (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nombre VARCHAR(100) NOT NULL,
    email VARCHAR(150) NOT NULL UNIQUE,
    activo TINYINT(1) NOT NULL DEFAULT 1
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 2. Cadenas de comida rápida
CREATE TABLE cadenas (
    id INT AUTO_INCREMENT PRIMARY KEY,
    nombre VARCHAR(100) NOT NULL UNIQUE,
    descripcion VARCHAR(255) NULL,
    activa TINYINT(1) NOT NULL DEFAULT 1
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 3. Categorías por cadena
--    La UNIQUE (id, cadena_id) permite que items la use como FK compuesta
--    y así la base garantiza que la categoría pertenece a la cadena del ítem.
CREATE TABLE categorias (
    id INT AUTO_INCREMENT PRIMARY KEY,
    cadena_id INT NOT NULL,
    nombre VARCHAR(100) NOT NULL,
    activa TINYINT(1) NOT NULL DEFAULT 1,
    CONSTRAINT fk_categorias_cadena
        FOREIGN KEY (cadena_id) REFERENCES cadenas(id)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    UNIQUE KEY uq_categoria_cadena (cadena_id, nombre),
    UNIQUE KEY uq_categorias_id_cadena (id, cadena_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 4. Catálogo: productos individuales y combos de cada cadena
--    FK compuesta (categoria_id, cadena_id): un ítem no puede apuntar a una
--    categoría de otra cadena (refuerza la validación de sp_crear_item).
CREATE TABLE items (
    id INT AUTO_INCREMENT PRIMARY KEY,
    cadena_id INT NOT NULL,
    categoria_id INT NOT NULL,
    tipo ENUM('PRODUCTO', 'COMBO') NOT NULL,
    nombre VARCHAR(120) NOT NULL,
    descripcion VARCHAR(255) NULL,
    precio DECIMAL(10, 2) NOT NULL,
    imagen_url VARCHAR(500) NULL,
    disponible TINYINT(1) NOT NULL DEFAULT 1,
    CONSTRAINT chk_item_precio CHECK (precio > 0),
    CONSTRAINT fk_items_cadena
        FOREIGN KEY (cadena_id) REFERENCES cadenas(id)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT fk_items_categoria
        FOREIGN KEY (categoria_id, cadena_id) REFERENCES categorias(id, cadena_id)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    INDEX idx_items_cadena_disp (cadena_id, disponible),
    INDEX idx_items_categoria (categoria_id),
    INDEX idx_items_nombre (nombre)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 5. Componentes que integran cada combo
--    FKs simples + triggers (abajo) que validan tipos y misma cadena:
--    una FK compuesta exigiría agregar cadena_id a esta tabla.
--    Nota: no se usa CHECK (combo_id <> producto_id) porque MariaDB lo
--    rechaza (error 1901) al ser columnas FK; el trigger ya lo garantiza
--    (un ítem no puede ser COMBO y PRODUCTO a la vez).
CREATE TABLE combo_componentes (
    combo_id INT NOT NULL,
    producto_id INT NOT NULL,
    cantidad INT NOT NULL DEFAULT 1,
    PRIMARY KEY (combo_id, producto_id),
    CONSTRAINT chk_combo_cantidad CHECK (cantidad > 0),
    CONSTRAINT fk_comp_combo
        FOREIGN KEY (combo_id) REFERENCES items(id)
        ON UPDATE CASCADE ON DELETE CASCADE,
    CONSTRAINT fk_comp_producto
        FOREIGN KEY (producto_id) REFERENCES items(id)
        ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

DELIMITER //

-- Trigger: al asignar un componente, el destino debe ser COMBO,
-- el componente debe ser PRODUCTO y ambos de la misma cadena.
CREATE TRIGGER trg_combo_componentes_before_insert
BEFORE INSERT ON combo_componentes
FOR EACH ROW
BEGIN
    DECLARE v_cadena_combo INT DEFAULT NULL;
    DECLARE v_cadena_prod INT DEFAULT NULL;
    DECLARE v_tipo_combo VARCHAR(10) DEFAULT NULL;
    DECLARE v_tipo_prod VARCHAR(10) DEFAULT NULL;

    SELECT cadena_id, tipo INTO v_cadena_combo, v_tipo_combo FROM items WHERE id = NEW.combo_id;
    SELECT cadena_id, tipo INTO v_cadena_prod, v_tipo_prod FROM items WHERE id = NEW.producto_id;

    IF v_cadena_combo IS NULL OR v_cadena_prod IS NULL THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'El combo o el producto indicado no existe.';
    END IF;

    IF v_tipo_combo <> 'COMBO' OR v_tipo_prod <> 'PRODUCTO' THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Tipos inválidos: el destino debe ser COMBO y el componente PRODUCTO.';
    END IF;

    IF v_cadena_combo <> v_cadena_prod THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'El combo y el producto deben pertenecer a la misma cadena.';
    END IF;
END//

CREATE TRIGGER trg_combo_componentes_before_update
BEFORE UPDATE ON combo_componentes
FOR EACH ROW
BEGIN
    DECLARE v_cadena_combo INT DEFAULT NULL;
    DECLARE v_cadena_prod INT DEFAULT NULL;
    DECLARE v_tipo_combo VARCHAR(10) DEFAULT NULL;
    DECLARE v_tipo_prod VARCHAR(10) DEFAULT NULL;

    SELECT cadena_id, tipo INTO v_cadena_combo, v_tipo_combo FROM items WHERE id = NEW.combo_id;
    SELECT cadena_id, tipo INTO v_cadena_prod, v_tipo_prod FROM items WHERE id = NEW.producto_id;

    IF v_cadena_combo IS NULL OR v_cadena_prod IS NULL THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'El combo o el producto indicado no existe.';
    END IF;

    IF v_tipo_combo <> 'COMBO' OR v_tipo_prod <> 'PRODUCTO' THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Tipos inválidos: el destino debe ser COMBO y el componente PRODUCTO.';
    END IF;

    IF v_cadena_combo <> v_cadena_prod THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'El combo y el producto deben pertenecer a la misma cadena.';
    END IF;
END//

DELIMITER ;

-- 6. Encabezado de pedidos
--    estado queda como texto libre con default 'CONFIRMADO' (ej.: EN_PREPARACION,
--    ENTREGADO, CANCELADO) para no acoplar la tabla a un ENUM cerrado.
CREATE TABLE pedidos (
    id INT AUTO_INCREMENT PRIMARY KEY,
    cliente_id INT NOT NULL,
    cadena_id INT NOT NULL,
    fecha_creacion DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    estado VARCHAR(30) NOT NULL DEFAULT 'CONFIRMADO',
    total DECIMAL(10, 2) NOT NULL,
    CONSTRAINT chk_pedido_total CHECK (total >= 0),
    CONSTRAINT fk_pedidos_cliente
        FOREIGN KEY (cliente_id) REFERENCES clientes(id)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT fk_pedidos_cadena
        FOREIGN KEY (cadena_id) REFERENCES cadenas(id)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    INDEX idx_pedidos_cliente (cliente_id, fecha_creacion),
    INDEX idx_pedidos_cadena_fecha (cadena_id, fecha_creacion),
    INDEX idx_pedidos_estado_fecha (estado, fecha_creacion)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 7. Detalle de pedidos (guarda el precio histórico unitario confirmado)
CREATE TABLE pedido_lineas (
    id INT AUTO_INCREMENT PRIMARY KEY,
    pedido_id INT NOT NULL,
    item_id INT NOT NULL,
    cantidad INT NOT NULL,
    precio_unitario DECIMAL(10, 2) NOT NULL,
    CONSTRAINT chk_linea_cantidad CHECK (cantidad > 0),
    CONSTRAINT chk_linea_precio CHECK (precio_unitario > 0),
    CONSTRAINT fk_lineas_pedido
        FOREIGN KEY (pedido_id) REFERENCES pedidos(id)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT fk_lineas_item
        FOREIGN KEY (item_id) REFERENCES items(id)
        ON UPDATE CASCADE ON DELETE RESTRICT,
    UNIQUE KEY uq_pedido_item (pedido_id, item_id),
    INDEX idx_lineas_item (item_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
