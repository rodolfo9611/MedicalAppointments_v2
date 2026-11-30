namespace MedicalAppointments.Reportes.Domain.DTOs;

/// <summary>
/// Estadísticas publicadas por el microservicio de notificaciones. No se recalculan en reportes.
/// </summary>
public sealed class NotificacionStatsDto
{
    /// <summary>Total de notificaciones generadas.</summary>
    public int TotalNotificaciones { get; set; }

    /// <summary>Notificaciones enviadas.</summary>
    public int Enviadas { get; set; }

    /// <summary>Notificaciones pendientes.</summary>
    public int Pendientes { get; set; }

    /// <summary>Notificaciones fallidas.</summary>
    public int Fallidas { get; set; }

    /// <summary>Tasa de efectividad informada por el servicio de notificaciones.</summary>
    public double TasaEfectividadPorcentaje { get; set; }

    /// <summary>Cantidad de notificaciones por canal publicada por el servicio.</summary>
    public List<NotificacionCanalDto> DesgloseCanales { get; set; } = new();
}

/// <summary>Par del canal y su cantidad, tal como lo publica Notificaciones.</summary>
public sealed class NotificacionCanalDto
{
    public string Canal { get; set; } = string.Empty;
    public int Cantidad { get; set; }
}
