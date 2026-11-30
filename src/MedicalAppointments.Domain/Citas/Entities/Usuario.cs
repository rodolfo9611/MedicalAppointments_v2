namespace MedicalAppointments.Domain.Citas.Entities;

/// <summary>
/// Usuario de demostración persistido en SQL Server. La validación de login se
/// resuelve contra esta tabla; los archivos de configuración solo la siembran.
/// </summary>
public class Usuario
{
    public int UsuarioID { get; set; }
    public string NombreUsuario { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;

    /// <summary>Doctor al que pertenece el usuario; 0 o null para roles no clínicos.</summary>
    public int? MedicoID { get; set; }

    public bool Activo { get; set; } = true;
    public string Salt { get; set; } = string.Empty;
    public string ContrasenaHash { get; set; } = string.Empty;
}
