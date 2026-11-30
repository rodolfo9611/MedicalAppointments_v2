namespace MedicalAppointments.Domain.Citas.Entities;

public class Cita
{
    public long CitaID { get; set; }
    public long PacienteID { get; set; }
    public int MedicoID { get; set; }
    public int? EspecialidadID { get; set; }
    public int? ConsultorioID { get; set; }
    public int EstadoCitaID { get; set; }
    public DateTime FechaHoraInicio { get; set; }
    public DateTime? FechaHoraFin { get; set; }
    public string? Motivo { get; set; }
    public string? Observaciones { get; set; }

    // Datos maestros de la cita: se capturan al agendar y se propagan
    // automáticamente a recetas, historial, notificaciones y reportes.
    public string? NombreMedico { get; set; }
    public string? Especialidad { get; set; }

    // Los estados oficiales siguen siendo 5. "En sala de espera" y "En consulta"
    // se representan con flags sobre CITADA, no con nuevos códigos de estado.
    public bool PacienteLlegado { get; set; }
    public DateTime? FechaLlegada { get; set; }
    public bool EnConsulta { get; set; }
    public DateTime? FechaInicioConsulta { get; set; }
    public bool PacienteAusente { get; set; }

    public int? UsuarioCreacionID { get; set; }
    public DateTime FechaCreacion { get; set; }
}
