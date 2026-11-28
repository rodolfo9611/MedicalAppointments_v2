namespace MedicalAppointments.Domain.Citas.Entities;

/// <summary>
/// Documento clínico (por ejemplo, un resultado de examen) asociado a una cita.
/// El archivo se almacena dentro de CitasDB para conservar una sola base de datos.
/// </summary>
public class DocumentoClinico
{
    public long DocumentoID { get; set; }
    public long CitaID { get; set; }
    public string NombreArchivo { get; set; } = string.Empty;
    public string TipoContenido { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public byte[] Contenido { get; set; } = Array.Empty<byte>();
    public long TamanoBytes { get; set; }
    public string? NombreMedico { get; set; }
    public DateTime FechaCarga { get; set; }
    public int? UsuarioCargaID { get; set; }
}
