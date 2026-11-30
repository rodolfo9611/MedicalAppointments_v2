namespace MedicalAppointments.Reportes.Application.DTOs;

/// <summary>Punto de una serie de tendencia del dashboard. Solo contiene agregados.</summary>
public sealed class DashboardTendenciaDto
{
    /// <summary>Etiqueta legible del día o mes.</summary>
    public string Etiqueta { get; set; } = string.Empty;

    /// <summary>Citas con inicio en el periodo.</summary>
    public int Citas { get; set; }

    /// <summary>Recetas vigentes emitidas en el periodo.</summary>
    public int Recetas { get; set; }

    /// <summary>Total combinado de citas y recetas.</summary>
    public int Total => Citas + Recetas;
}

/// <summary>Participación de un canal de notificaciones en el total.</summary>
public sealed class DashboardCanalDto
{
    /// <summary>Nombre del canal.</summary>
    public string Canal { get; set; } = string.Empty;

    /// <summary>Cantidad de notificaciones del canal.</summary>
    public int Cantidad { get; set; }
}
