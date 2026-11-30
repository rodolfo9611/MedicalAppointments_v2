namespace MedicalAppointments.Notifications.Domain.Entities;

/// <summary>Catálogo de canales de entrega de notificaciones.</summary>
public class Canal
{
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
}
