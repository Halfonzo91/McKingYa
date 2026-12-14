namespace McKingYa.Servicios;

/// <summary>Datos inválidos para una regla de negocio (en la API será un 400).</summary>
public class ValidacionNegocioException(string mensaje) : Exception(mensaje);

/// <summary>El recurso pedido no existe (en la API será un 404).</summary>
public class RecursoNoEncontradoException(string mensaje) : Exception(mensaje);

/// <summary>
/// Al confirmar, un precio o una disponibilidad difieren de los aceptados
/// en la vista previa: hay que volver a cotizar (en la API será un 409).
/// </summary>
public class CambiosEnPedidoException(string mensaje) : Exception(mensaje);
