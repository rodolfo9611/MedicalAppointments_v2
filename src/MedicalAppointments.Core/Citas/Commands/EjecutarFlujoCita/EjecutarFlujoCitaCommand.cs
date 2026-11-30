using MediatR;
using MedicalAppointments.Core.Citas.DTOs;

namespace MedicalAppointments.Core.Citas.Commands.EjecutarFlujoCita;

/// <summary>
/// Acciones del flujo clínico que conservan los 5 estados oficiales.
/// La identidad del médico viaja desde el JWT, nunca desde el cuerpo.
/// </summary>
public sealed record EjecutarFlujoCitaCommand(
    long CitaID,
    string Accion,
    string? Motivo,
    DateTime? NuevaFechaHoraInicio,
    DateTime? NuevaFechaHoraFin,
    int? MedicoIDToken) : IRequest<GetCitaDto?>;
