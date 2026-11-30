// SIMULADO - HISTORIAL DEMO
// Modelos de observabilidad ligera. No representan tablas de la BD clínica real.
namespace MedicalAppointments.Api.Observabilidad;

/// <summary>
/// Incidente histórico simulado. Todos los registros sembrados son de demostración.
/// </summary>
public sealed class IncidenteObservabilidad
{
    public int Id { get; set; }
    public DateTime Fecha { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string Modulo { get; set; } = string.Empty;
    public string Mensaje { get; set; } = string.Empty;
    public string Usuario { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public int? DoctorId { get; set; }
    public long? CitaId { get; set; }
    public string TraceId { get; set; } = string.Empty;
    public long DuracionMs { get; set; }
    public string Causa { get; set; } = string.Empty;
    public string Solucion { get; set; } = string.Empty;
    public string Estado { get; set; } = "RESUELTO";
    public int TiempoResolucionMin { get; set; }
    public List<PasoTraza> Traza { get; set; } = new();
}

/// <summary>
/// Paso de la traza simulada Angular -> API -> BD -> Angular.
/// </summary>
public sealed class PasoTraza
{
    public int Orden { get; set; }
    public string Etapa { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public long DuracionMs { get; set; }
    public string Resultado { get; set; } = string.Empty;
}
