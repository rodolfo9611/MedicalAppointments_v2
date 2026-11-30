using MedicalAppointments.Domain.Citas.DTOs;
using MedicalAppointments.Domain.Citas.Entities;
using Nuget.Persistence.Abstractions;

namespace MedicalAppointments.Domain.Citas.Interfaces;

public interface ICitaRepository : IRepository<Cita, long>
{
    /// <summary>Indica si el médico ya tiene una cita activa en el intervalo.</summary>
    Task<bool> ExisteSolapamientoAsync(
        int medicoID,
        DateTime inicio,
        DateTime fin,
        long? citaIdExcluida,
        CancellationToken cancellationToken = default);

    /// <summary>Intervalos ocupados por el médico durante un día.</summary>
    Task<IReadOnlyList<IntervaloHorario>> ObtenerIntervalosOcupadosAsync(
        int medicoID,
        DateTime dia,
        CancellationToken cancellationToken = default);

    /// <summary>Inserta la cita solo si no hay solape. Comprobación y guardado son atómicos.</summary>
    Task<long> CrearCitaConDisponibilidadAsync(
        Cita cita,
        CancellationToken cancellationToken = default);

    /// <summary>Actualiza la cita solo si no hay solape. Comprobación y guardado son atómicos.</summary>
    Task ActualizarCitaConDisponibilidadAsync(
        Cita cita,
        CancellationToken cancellationToken = default);
}
