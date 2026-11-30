using MedicalAppointments.Domain.Citas.DTOs;
using MedicalAppointments.Domain.Citas.Entities;
using MedicalAppointments.Domain.Citas.Enums;
using MedicalAppointments.Domain.Citas.Exceptions;
using MedicalAppointments.Domain.Citas.Interfaces;
using MedicalAppointments.Persistence.Citas.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Nuget.Persistence.Implementations;

namespace MedicalAppointments.Persistence.Citas.Repositories;

public class CitaRepository : Repository<Cita, long>, ICitaRepository
{
    private const int MinutosBloque = 30;
    private readonly CitasDbContext _context;

    public CitaRepository(CitasDbContext context) : base(context)
    {
        _context = context;
    }

    public async Task<bool> ExisteSolapamientoAsync(
        int medicoID,
        DateTime inicio,
        DateTime fin,
        long? citaIdExcluida,
        CancellationToken cancellationToken = default)
    {
        var excluida = citaIdExcluida ?? 0;
        var cancelada = (int)EstadoCitaEnum.Cancelada;

        if (Context.Database.IsSqlServer())
        {
            // UPDLOCK + HOLDLOCK evita que dos peticiones concurrentes pasen la comprobación.
            return await _context.Citas
                .FromSqlInterpolated($@"
                    SELECT c.*
                    FROM [clinica].[Citas] AS c WITH (UPDLOCK, HOLDLOCK)
                    WHERE c.MedicoID = {medicoID}
                      AND c.EstadoCitaID <> {cancelada}
                      AND c.CitaID <> {excluida}
                      AND c.FechaHoraInicio < {fin}
                      AND COALESCE(c.FechaHoraFin, DATEADD(minute, {MinutosBloque}, c.FechaHoraInicio)) > {inicio}")
                .AnyAsync(cancellationToken);
        }

        return await _context.Citas
            .AsNoTracking()
            .AnyAsync(c =>
                c.MedicoID == medicoID &&
                c.EstadoCitaID != cancelada &&
                c.CitaID != excluida &&
                c.FechaHoraInicio < fin &&
                (c.FechaHoraFin ?? c.FechaHoraInicio.AddMinutes(MinutosBloque)) > inicio,
                cancellationToken);
    }

    public async Task<IReadOnlyList<IntervaloHorario>> ObtenerIntervalosOcupadosAsync(
        int medicoID,
        DateTime dia,
        CancellationToken cancellationToken = default)
    {
        var inicioDia = dia.Date;
        var finDia = inicioDia.AddDays(1);
        var cancelada = (int)EstadoCitaEnum.Cancelada;

        var citas = await _context.Citas
            .AsNoTracking()
            .Where(c =>
                c.MedicoID == medicoID &&
                c.EstadoCitaID != cancelada &&
                c.FechaHoraInicio < finDia &&
                (c.FechaHoraFin ?? c.FechaHoraInicio.AddMinutes(MinutosBloque)) > inicioDia)
            .Select(c => new { c.FechaHoraInicio, c.FechaHoraFin })
            .ToListAsync(cancellationToken);

        return citas
            .Select(c => new IntervaloHorario(
                c.FechaHoraInicio,
                c.FechaHoraFin ?? c.FechaHoraInicio.AddMinutes(MinutosBloque)))
            .ToList();
    }

    public async Task<long> CrearCitaConDisponibilidadAsync(
        Cita cita,
        CancellationToken cancellationToken = default)
    {
        var fin = cita.FechaHoraFin ?? cita.FechaHoraInicio.AddMinutes(MinutosBloque);
        var transaccion = await IniciarTransaccionAsync(cancellationToken);

        try
        {
            if (await ExisteSolapamientoAsync(cita.MedicoID, cita.FechaHoraInicio, fin, null, cancellationToken))
                throw new ConflictoHorarioException("El médico ya tiene una cita en ese horario. Seleccione otro espacio disponible.");

            await DbSet.AddAsync(cita, cancellationToken);
            await Context.SaveChangesAsync(cancellationToken);
            if (transaccion is not null) await transaccion.CommitAsync(cancellationToken);
            return cita.CitaID;
        }
        catch
        {
            if (transaccion is not null) await transaccion.RollbackAsync(cancellationToken);
            throw;
        }
        finally
        {
            if (transaccion is not null) await transaccion.DisposeAsync();
        }
    }

    public async Task ActualizarCitaConDisponibilidadAsync(
        Cita cita,
        CancellationToken cancellationToken = default)
    {
        var fin = cita.FechaHoraFin ?? cita.FechaHoraInicio.AddMinutes(MinutosBloque);
        var transaccion = await IniciarTransaccionAsync(cancellationToken);

        try
        {
            if (cita.EstadoCitaID != (int)EstadoCitaEnum.Cancelada &&
                await ExisteSolapamientoAsync(cita.MedicoID, cita.FechaHoraInicio, fin, cita.CitaID, cancellationToken))
                throw new ConflictoHorarioException("El médico ya tiene una cita en ese horario. Seleccione otro espacio disponible.");

            DbSet.Update(cita);
            await Context.SaveChangesAsync(cancellationToken);
            if (transaccion is not null) await transaccion.CommitAsync(cancellationToken);
        }
        catch
        {
            if (transaccion is not null) await transaccion.RollbackAsync(cancellationToken);
            throw;
        }
        finally
        {
            if (transaccion is not null) await transaccion.DisposeAsync();
        }
    }

    private async Task<IDbContextTransaction?> IniciarTransaccionAsync(CancellationToken cancellationToken)
        => Context.Database.IsRelational()
            ? await Context.Database.BeginTransactionAsync(cancellationToken)
            : null;
}
