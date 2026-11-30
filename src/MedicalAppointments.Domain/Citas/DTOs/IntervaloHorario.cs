namespace MedicalAppointments.Domain.Citas.DTOs;

/// <summary>Intervalo ocupado por una cita; se usa para pintar la agenda disponible.</summary>
public sealed record IntervaloHorario(DateTime Inicio, DateTime Fin);
