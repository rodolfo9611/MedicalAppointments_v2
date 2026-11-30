namespace MedicalAppointments.Domain.Citas.Entities;

/// <summary>Catálogo de perfiles permitidos por el JWT.</summary>
public class Rol
{
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
}
