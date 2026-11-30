namespace MedicalAppointments.Domain.Citas.DTOs;

/// <summary>Metadatos de un documento clínico adjunto a una cita.</summary>
public class DocumentoClinicoDto
{
    public long DocumentoID { get; set; }
    public long CitaID { get; set; }
    public string NombreArchivo { get; set; } = string.Empty;
    public string TipoContenido { get; set; } = string.Empty;
    public string Categoria { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public long TamanoBytes { get; set; }
    public string? NombreMedico { get; set; }
    public DateTime FechaCarga { get; set; }
}
