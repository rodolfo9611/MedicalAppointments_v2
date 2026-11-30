namespace MedicalAppointments.Domain.Citas.Exceptions;

/// <summary>
/// El horario solicitado ya está ocupado por otra cita del mismo médico.
/// Se traduce a HTTP 409 en la capa API.
/// </summary>
public sealed class ConflictoHorarioException : Exception
{
    public ConflictoHorarioException(string message) : base(message)
    {
    }
}
