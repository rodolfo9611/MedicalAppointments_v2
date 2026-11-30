using MediatR;
using MedicalAppointments.RecetasMedicas.Application.Common;
using MedicalAppointments.RecetasMedicas.Application.DTOs;

namespace MedicalAppointments.RecetasMedicas.Application.Commands.CreateRecetaMedica;

/// <summary>
/// Única forma de crear una receta: asociada a una cita del doctor autenticado
/// que esté en consulta. El cuerpo no incluye datos de paciente, cita, médico ni fecha.
/// </summary>
public sealed record CreateRecetaMedicaCommand(
    long CitaID,
    string Diagnostico,
    string Indicaciones,
    string Tratamiento,
    string? Observaciones,
    int? MedicoIDToken) : IRequest<ApplicationResult<RecetaMedicaDto>>;
