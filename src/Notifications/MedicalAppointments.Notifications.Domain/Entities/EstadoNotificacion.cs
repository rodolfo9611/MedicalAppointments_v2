namespace MedicalAppointments.Notifications.Domain.Entities;

/// <summary>Catálogo de estados del ciclo de vida de una notificación.</summary>
public class EstadoNotificacion
{
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
}
