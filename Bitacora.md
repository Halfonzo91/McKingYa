Bitácora de Desarrollo – Proyecto McKingYa

    Curso / División: 5.º 8.ª
       
    Lab. POO - McKingYa

    Instancia: Plan de Recuperación – Diciembre 2026 / Febrero 2027

    Materias articuladas: Laboratorio de Objetos, Análisis de Sistemas, Administración y Gestión de Bases de Datos

    Tecnologías base: .NET 10 (Minimal APIs), C#, MySQL 8.4 LTS, Dapper 2.x, MySqlConnector 2.x
       
    
    Registro de Avances

    Etapa 1: Repositorio, Arquitectura Base y MySQL

    Fecha: 09/12/2026

    Objetivos de la jornada:

    - Configurar el repositorio de GitHub para el proyecto McKingYa.
    - Inicializar el repositorio del equipo en GitHub y definir la estructura de carpetas (src/, sql/).
    - Configurar la solución .NET 10 respetando la arquitectura en capas (Web API -> Servicios -> Persistencia).

    Fecha: 14/12/2026

    Objetivos de la jornada:

       Se desarrolló la base de datos del proyecto McKingYa en MySQL, incluyendo la creación de tablas, relaciones, procedimientos almacenados, vistas y datos de prueba, garantizando la integridad y consistencia de la información.

    Etapa 2: Persistencia con Dapper

    Fecha: 14/12/2026

    - Se implementó la capa McKingYa.Persistencia: interfaces y repositorios Dapper (Cliente, Cadena, Categoria, Item y Pedido) con apertura de conexiones centralizada en RepositorioBase (MySqlConnector) y la cadena de conexión recibida desde la configuración.
    - Las lecturas utilizan tablas y vistas parametrizadas (menú con búsqueda por nombre y filtro por categoría; consultas de administración con registros inactivos) y las escrituras llaman a los procedimientos almacenados de la Etapa 1. El registro de pedidos es atómico: el responsable del commit/rollback es sp_registrar_pedido.
    - Se crearon las pruebas de integración McKingYa.Persistencia.Tests (6/6 correctas con dotnet test): lectura de catálogo, creación/edición de cadena, categoría, producto y combo, registro de pedido completo y rollback sin filas parciales ante un ítem inválido.

    Etapa 3 (primera mitad): Servicios de aplicación

    Fecha: 14/12/2026

    - Se implementó la capa McKingYa.Servicios con sus modelos de entrada y salida: CatalogoServicio (reglas de cadenas, categorías, productos y combos; menú disponible separado de la consulta de administración) y PedidoServicio (vista previa con precios vigentes sin guardar, confirmación que revalida cliente, cadena única, cantidades, disponibilidad y precios aceptados, historial por cliente y detalle por pedido).
    - Los servicios verificados con repositorios simulados reproducen el caso de cierre: dos combos de $3.200 y una limonada de $900 suman $7.300, y se rechazan cliente inexistente, carrito mixto, ítem desactivado, cantidad no positiva y precio cambiado.
    - Pendiente para completar la Etapa 3: el proyecto de pruebas unitarias de servicios (dotnet test con repositorios simulados). La Etapa 4 (endpoints) todavía no se implementó.