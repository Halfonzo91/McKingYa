-- ==========================================================
-- McKingYa - Paso 0: creación de la base de datos y el usuario
-- Ejecutar UNA sola vez, conectado como root/Admin (no como 5to_agbd).
-- Sintaxis válida en MySQL 8.x / 8.4 LTS (y MariaDB 10.5+).
-- ==========================================================

CREATE DATABASE IF NOT EXISTS `5bd_McKingYa`
    DEFAULT CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;

-- Usuario que usa la API (.NET + MySqlConnector).
-- La cadena de conexión está en McKingYa.Api/appsettings.json:
--   Server=localhost;Port=3306;Database=5bd_McKingYa;Uid=5to_agbd;Pwd=Trigg3rs!;
-- Se crean las dos cuentas porque 'localhost' (socket) y '127.0.0.1' (TCP)
-- se tratan como hosts distintos en MySQL.
CREATE USER IF NOT EXISTS '5to_agbd'@'localhost' IDENTIFIED BY 'Trigg3rs!';
CREATE USER IF NOT EXISTS '5to_agbd'@'127.0.0.1' IDENTIFIED BY 'Trigg3rs!';

-- Permisos mínimos sobre esta única base: leer, escribir y ejecutar procedimientos.
GRANT SELECT, INSERT, UPDATE, DELETE, EXECUTE ON `5bd_McKingYa`.* TO '5to_agbd'@'localhost';
GRANT SELECT, INSERT, UPDATE, DELETE, EXECUTE ON `5bd_McKingYa`.* TO '5to_agbd'@'127.0.0.1';

FLUSH PRIVILEGES;

-- Verificación rápida
SHOW GRANTS FOR '5to_agbd'@'127.0.0.1';
