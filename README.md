# McKingYa
McKingYa Web API para pedidos de comida rápida

## Tecnologías

- .NET 10 (SDK 10.0.x, destino `net10.0`), C#, Minimal APIs (Etapa 4, en construcción)
- MySQL 8.4 LTS (InnoDB)
- Dapper 2.x + MySqlConnector (capa `McKingYa.Persistencia`)

## Arquitectura

```
McKingYa.Api            (HTTP, Minimal APIs)                 -> Etapa 4 (pendiente)
McKingYa.Servicios      (lógica de negocio, sin SQL ni HTTP) -> Etapa 3
McKingYa.Persistencia   (interfaces + repositorios Dapper)   -> Etapa 2
        |
        v
MySQL 5bd_McKingYa      (tablas, vistas y procedimientos)    -> Etapa 1
```

## Base de datos (Etapa 1)

Durante el fin de semana del 12 y 13 de diciembre de 2026, se desarrolló la base de datos del proyecto McKingYa en MySQL, incluyendo la creación de tablas, relaciones, procedimientos almacenados, vistas y datos de prueba, garantizando la integridad y consistencia de la información.

Scripts en `sql/`, en este orden de ejecución (el primero requiere un usuario administrador):

1. `00_CrearBDyUsuario.sql` — crea la BD `5bd_McKingYa` y el usuario de la aplicación.
2. `ddl.sql` — esquema: tablas, claves, índices y restricciones (borra y recrea las tablas).
3. `Procedimientos.sql` — rutinas de catálogo y registro transaccional de pedidos.
4. `Vistas.sql` — vistas de lectura (menú disponible, pedidos, detalle, combos).
5. `Datos.sql` — datos de prueba: clientes ficticios **ID 1 y 2** (activos; el ID 3 es inactivo para pruebas de rechazo), 3 cadenas con categorías, productos y combos, y 2 pedidos de ejemplo.
6. `Pruebas.sql` — verificación manual por SQL (opcional).

## Configuración de conexión

Ejemplo **sin credenciales reales** (reemplazar usuario y clave por los del entorno local):

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Port=3306;Database=5bd_McKingYa;Uid=USUARIO;Pwd=********;"
}
```

La API lee esta cadena con `IConfiguration.GetConnectionString("DefaultConnection")` y la pasa a los repositorios de persistencia. En el repo, `McKingYa.Api/appsettings.json` trae la configuración de desarrollo local.

## Persistencia (Etapa 2) y Servicios (Etapa 3)

- `McKingYa.Persistencia`: interfaces y repositorios Dapper (`IClienteRepositorio`, `ICadenaRepositorio`, `ICategoriaRepositorio`, `IItemRepositorio`, `IPedidoRepositorio`). Centraliza la apertura de conexiones en `RepositorioBase`; las lecturas van contra tablas/vistas parametrizadas y las escrituras llaman a los procedimientos almacenados. La transacción del pedido es responsabilidad de `sp_registrar_pedido` en MySQL (commit/rollback ahí; el repositorio solo lo invoca).
- `McKingYa.Servicios` (primera mitad de la Etapa 3): `CatalogoServicio` y `PedidoServicio` con modelos de entrada/salida. Aplican las reglas de negocio sin SQL ni HTTP: vista previa con precios vigentes, confirmación que revalida cliente, cadena única, cantidades, disponibilidad y precios aceptados. Pendiente: pruebas unitarias de servicios.

## Pruebas

```bash
# Pruebas de integración de persistencia contra MySQL
# (requieren la base creada y sembrada con los scripts de sql/)
dotnet test McKingYa.Persistencia.Tests
```

Cadena de conexión de las pruebas: variable de entorno `MCKINGYA_CONNECTION_STRING` o, si no está definida, la de desarrollo local. Las pruebas escriben datos en la BD (pedidos y cadenas de prueba).

## Arranque de la API

> Etapa 4 (endpoints) todavía no implementada; se documentará al completarla.

```bash
dotnet build McKingYa.slnx
```
