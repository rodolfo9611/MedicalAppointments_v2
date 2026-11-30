namespace MedicalAppointments.Domain.Citas.Entities;

public class EstadoCita
{
    public int EstadoCitaID { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public int Orden { get; set; }
    public bool Activo { get; set; } = true;
}
