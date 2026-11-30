namespace MedicalAppointments.Notifications.Domain.Entities;

/// <summary>Catálogo de tipos de notificación (equivalente a TipoNotificacionEnum).</summary>
public class TipoNotificacion
{
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
}
