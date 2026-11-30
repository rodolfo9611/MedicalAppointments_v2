using Serilog;

// SIMULADO - HISTORIAL DEMO
// Seeder en memoria: NO crea tablas, NO escribe en CitasDB y NO provoca errores en vivo.
namespace MedicalAppointments.Api.Observabilidad;

/// <summary>
/// Historial de incidentes simulado con apariencia de producción. Se siembra una sola vez
/// al iniciar la API y solo se expone mediante endpoints de lectura.
/// </summary>
public sealed class IncidenteObservabilidadStore
{
    private readonly List<IncidenteObservabilidad> _incidentes = new();

    // DATOS SIMULADOS PARA DEMO - HISTORIAL. Si ya hay datos no se vuelve a sembrar.
    public void Seed()
    {
        if (_incidentes.Count > 0) return;

        // SIMULADO - HISTORIAL DEMO: 18 incidentes de los últimos 14 días, todos resueltos.
        var similados = new List<IncidenteObservabilidad>
        {
            Nuevo(1, new DateTime(2026, 11, 29, 8, 5, 0), "ERROR", "Citas",
                "Recepción no pudo crear cita: agotado el pool de conexiones",
                "lorena", "Recepcionista", 1, 9013, "r8s9t0", 3600,
                "Pool de conexiones agotado al confirmar la cita",
                "Se aumento el pool, se agrego el indice IX_Citas_MedicoID_Fecha y se reinicio el servicio", 8),

            Nuevo(2, new DateTime(2026, 11, 28, 9, 14, 0), "ERROR", "Citas",
                "Recepción no pudo crear cita para el DoctorId 3",
                "recepcionista", "Recepcionista", 3, 9014, "a1b2c3", 4200,
                "Timeout en BD al insertar la cita",
                "Se reinicio la conexion y se agrego el indice IX_Citas_MedicoID_Fecha", 18),

            Nuevo(3, new DateTime(2026, 11, 28, 15, 47, 0), "LENTO", "Calendario",
                "Carga semanal del calendario del medico tardo 3.8s",
                "medico", "Medico", 1, null, "b2c3d4", 3800,
                "Consulta de citas sin indice por rango de fecha",
                "Se ajusto la consulta y se agrego paginacion por rango", 11),

            Nuevo(4, new DateTime(2026, 11, 27, 10, 22, 0), "ERROR", "Login",
                "Login fallo 5 veces seguidas para Recepción",
                "lorena", "Recepcionista", null, null, "c3d4e5", 1200,
                "Contrasena expirada tras la politica de caducidad",
                "Se restablecio la contrasena y se ajusto la politica de aviso", 9),

            Nuevo(5, new DateTime(2026, 11, 27, 13, 5, 0), "ADVERTENCIA", "Citas",
                "6 pacientes ausentados en Pediatrica en una sola jornada",
                "adelio", "Medico", 8, null, "d4e5f6", 2100,
                "Confirmaciones de cita sin respuesta",
                "Se llamo a los pacientes y se reactivaron recordatorios WhatsApp", 24),

            Nuevo(6, new DateTime(2026, 11, 26, 11, 2, 0), "LENTO", "Recetas",
                "Crear receta tardo 3.8s en Cardiologia",
                "medico", "Medico", 1, 9003, "e5f6g7", 3800,
                "Consulta de historial sin indice por CitaID",
                "Se optimizo la query y se uso el indice IX_RecetasMedicas_CitaID", 14),

            Nuevo(7, new DateTime(2026, 11, 26, 16, 31, 0), "ERROR", "Citas",
                "Cambio de estado devolvio 409 por cita duplicada",
                "recepcionista", "Recepcionista", 3, 9015, "f6g7h8", 1750,
                "Doble clic del usuario al ejecutar el flujo clinico",
                "Se deshabilito el boton durante el envio y se reforzo la validacion 409", 12),

            Nuevo(8, new DateTime(2026, 11, 25, 16, 40, 0), "ERROR", "Login",
                "Login fallo 5 veces para el perfil Recepción",
                "recepcionista", "Recepcionista", null, null, "g7h8i9", 980,
                "Contrasena expirada",
                "Se restablecio la contrasena demo y se verifico el hash en seguridad.Usuarios", 7),

            Nuevo(9, new DateTime(2026, 11, 25, 8, 55, 0), "ADVERTENCIA", "Doctores",
                "Catalogo de medicos sin especialidad asignada",
                "admin", "Admin", 8, null, "h8i9j0", 1450,
                "Alta incompleta en el maestro de doctores",
                "Se completo la especialidad y se valido el catalogo", 16),

            Nuevo(10, new DateTime(2026, 11, 24, 12, 18, 0), "LENTO", "Calendario",
                "Calendario lento en hora pico 10:00-11:00",
                "admin", "Admin", null, null, "i9j0k1", 5200,
                "Patron N+1 al resolver nombre de medico por cada cita",
                "Se reemplazo por una consulta agregada y se cacheo el maestro", 21),

            Nuevo(11, new DateTime(2026, 11, 24, 17, 44, 0), "ERROR", "Recetas",
                "Receta guardada sin dosis en el tratamiento",
                "medico", "Medico", 1, 9004, "j0k1l2", 1320,
                "Faltaba validacion del campo Tratamiento en la request",
                "Se agrego validacion obligatoria y mensaje claro al usuario", 10),

            Nuevo(12, new DateTime(2026, 11, 23, 9, 37, 0), "ERROR", "Citas",
                "Cita duplicada al reintentar la creacion desde la agenda",
                "adelio", "Medico", 8, 9016, "k1l2m3", 1680,
                "Reintento del frontend sin idempotencia",
                "Se agrego llave unica por medico/fecha y respuesta 409 controlada", 15),

            Nuevo(13, new DateTime(2026, 11, 23, 14, 12, 0), "ADVERTENCIA", "Calendario",
                "Muchas citas sin confirmar en la agenda de la tarde",
                "lorena", "Recepcionista", 3, null, "l2m3n4", 2600,
                "Recordatorios enviados demasiado tarde",
                "Se reprogramaron recordatorios WhatsApp 24h antes", 19),

            Nuevo(14, new DateTime(2026, 11, 22, 10, 20, 0), "ADVERTENCIA", "Citas",
                "6 ausentados en Pediatría durante la mañana",
                "adelio", "Medico", 8, null, "m3n4o5", 2300,
                "Pacientes sin confirmacion de asistencia",
                "Se llamo a cada paciente para confirmar y se liberaron los bloques", 22),

            Nuevo(15, new DateTime(2026, 11, 21, 15, 6, 0), "ERROR", "Recetas",
                "Impresion de receta en blanco desde el modulo de recetas",
                "adelio", "Medico", 8, 9005, "n4o5p6", 3100,
                "Fuente tipografica faltante en la plantilla PDF",
                "Se embutio la fuente en la plantilla y se valido la impresion", 17),

            Nuevo(16, new DateTime(2026, 11, 20, 11, 49, 0), "LENTO", "Doctores",
                "Listado de especialidades lento al abrir el login",
                "admin", "Admin", null, null, "o5p6q7", 2900,
                "Consulta al catalogo sin cache",
                "Se agrego cache de 10 minutos para el catalogo de doctores", 13),

            Nuevo(17, new DateTime(2026, 11, 18, 8, 33, 0), "ERROR", "Calendario",
                "Solape detectado al reprogramar una cita",
                "medico", "Medico", 3, 9017, "p6q7r8", 4100,
                "Validacion de solape desactualizada en el rango 08:00-18:00",
                "Se corrigio la validacion y se agrego bloqueo optimista", 20),

            Nuevo(18, new DateTime(2026, 11, 16, 16, 12, 0), "ADVERTENCIA", "Citas",
                "Sobrecupo de agenda al cierre del dia",
                "recepcionista", "Recepcionista", 1, null, "q7r8s9", 1950,
                "Bloques fuera del horario permitido",
                "Se reforzo la validacion de 08:00-18:00 y bloques de 30 minutos", 12)
        };

        _incidentes.AddRange(similados);
        Log.Information("SIMULADO - HISTORIAL DEMO cargado: {Total} incidentes", _incidentes.Count);
    }

    /// <summary>Devuelve todos los incidentes simulados.</summary>
    public IReadOnlyList<IncidenteObservabilidad> ObtenerTodos() => _incidentes.ToList();

    /// <summary>Lista con filtros opcionales por tipo, modulo y estado.</summary>
    public IReadOnlyList<IncidenteObservabilidad> ObtenerFiltrados(
        string? tipo,
        string? modulo,
        string? estado) =>
        _incidentes
            .Where(i => string.IsNullOrWhiteSpace(tipo) || i.Tipo.Equals(tipo, StringComparison.OrdinalIgnoreCase))
            .Where(i => string.IsNullOrWhiteSpace(modulo) || i.Modulo.Equals(modulo, StringComparison.OrdinalIgnoreCase))
            .Where(i => string.IsNullOrWhiteSpace(estado) || i.Estado.Equals(estado, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(i => i.Fecha)
            .ToList();

    /// <summary>Detalle por identificador, incluida la traza paso a paso.</summary>
    public IncidenteObservabilidad? ObtenerPorId(int id) =>
        _incidentes.FirstOrDefault(i => i.Id == id);

    /// <summary>Resumen agregado del historial simulado.</summary>
    public object ObtenerResumen()
    {
        var resueltos = _incidentes.Where(i => i.Estado == "RESUELTO").ToList();
        var moduloMasErrores = _incidentes
            .Where(i => i.Tipo == "ERROR")
            .GroupBy(i => i.Modulo)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key)
            .Select(g => g.Key)
            .FirstOrDefault() ?? "-";

        return new
        {
            totalIncidentes = _incidentes.Count,
            resueltos = resueltos.Count,
            enRevision = _incidentes.Count(i => i.Estado == "EN REVISIÓN"),
            tiempoPromedioResolucionMin = resueltos.Count == 0
                ? 0
                : Math.Round(resueltos.Average(i => i.TiempoResolucionMin), 1),
            moduloConMasErrores = moduloMasErrores,
            origen = "SIMULADO - HISTORIAL DEMO"
        };
    }

    // SIMULADO - HISTORIAL DEMO: construye una traza determinista Angular -> API -> BD -> Angular.
    private static IncidenteObservabilidad Nuevo(
        int id,
        DateTime fecha,
        string tipo,
        string modulo,
        string mensaje,
        string usuario,
        string rol,
        int? doctorId,
        long? citaId,
        string traceId,
        long duracionMs,
        string causa,
        string solucion,
        int tiempoResolucionMin)
    {
        var incidente = new IncidenteObservabilidad
        {
            Id = id,
            Fecha = fecha,
            Tipo = tipo,
            Modulo = modulo,
            Mensaje = mensaje,
            Usuario = usuario,
            Rol = rol,
            DoctorId = doctorId,
            CitaId = citaId,
            TraceId = traceId,
            DuracionMs = duracionMs,
            Causa = causa,
            Solucion = solucion,
            Estado = "RESUELTO",
            TiempoResolucionMin = tiempoResolucionMin
        };

        incidente.Traza = ConstruirTraza(incidente);
        return incidente;
    }

    private static List<PasoTraza> ConstruirTraza(IncidenteObservabilidad i)
    {
        var angularMs = Math.Max(10, (long)Math.Round(i.DuracionMs * 0.12));
        var apiMs = Math.Max(10, (long)Math.Round(i.DuracionMs * 0.18));
        var renderMs = Math.Max(10, (long)Math.Round(i.DuracionMs * 0.10));
        var bdMs = Math.Max(1, i.DuracionMs - angularMs - apiMs - renderMs);

        var resultadoError = i.Tipo == "ERROR";
        var estadoBd = resultadoError ? "ERROR" : i.Tipo == "ADVERTENCIA" ? "OK con aviso" : "OK (lento)";

        return new List<PasoTraza>
        {
            new()
            {
                Orden = 1,
                Etapa = "Angular",
                Descripcion = $"Request desde la UI del modulo {i.Modulo} con TraceId {i.TraceId}",
                DuracionMs = angularMs,
                Resultado = "Enviado"
            },
            new()
            {
                Orden = 2,
                Etapa = "API",
                Descripcion = $"Middleware, autorizacion y controller de {i.Modulo}; usuario {i.Usuario}",
                DuracionMs = apiMs,
                Resultado = resultadoError ? "Excepcion propagada" : "Procesado"
            },
            new()
            {
                Orden = 3,
                Etapa = "BD",
                Descripcion = $"Consulta/transaccion en SQL Server para {i.Modulo}: {i.Causa}",
                DuracionMs = bdMs,
                Resultado = estadoBd
            },
            new()
            {
                Orden = 4,
                Etapa = "Angular",
                Descripcion = resultadoError
                    ? "Se mostro mensaje de error y se cerro la peticion"
                    : "Se renderizo la respuesta y se cerro la peticion",
                DuracionMs = renderMs,
                Resultado = resultadoError ? "HTTP 500 en UI" : "HTTP 200 en UI"
            }
        };
    }
}
