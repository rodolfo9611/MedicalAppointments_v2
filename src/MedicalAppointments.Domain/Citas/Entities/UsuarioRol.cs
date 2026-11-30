namespace MedicalAppointments.Domain.Citas.Entities;

/// <summary>
/// Asignación efectiva de un rol a un usuario. Un usuario puede tener más de un
/// perfil (por ejemplo, Doctor y Administrador) sin duplicar filas de Usuarios.
/// </summary>
public class UsuarioRol
{
    public int UsuarioID { get; set; }
    public string RolCodigo { get; set; } = string.Empty;
}
