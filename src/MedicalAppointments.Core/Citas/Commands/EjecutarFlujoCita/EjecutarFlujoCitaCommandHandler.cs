using MediatR;
using MedicalAppointments.Core.Citas.Common;
using MedicalAppointments.Core.Citas.DTOs;
using MedicalAppointments.Domain.Citas.Enums;
using MedicalAppointments.Domain.Citas.Integration;
using MedicalAppointments.Domain.Citas.Interfaces;

namespace MedicalAppointments.Core.Citas.Commands.EjecutarFlujoCita;

public sealed class EjecutarFlujoCitaCommandHandler
    : IRequestHandler<EjecutarFlujoCitaCommand, GetCitaDto?>
{
    private static readonly HashSet<string> Acciones = new(StringComparer.OrdinalIgnoreCase)
    {
        "Llegada", "NoLlego", "EnConsulta", "Concluida",
        "PendienteResultados", "Ausentado", "Reagendar"
    };

    private readonly ICitaRepository _citaRepository;
    private readonly IHistorialClinicoClient _historialClinicoClient;

    public EjecutarFlujoCitaCommandHandler(
        ICitaRepository citaRepository,
        IHistorialClinicoClient historialClinicoClient)
    {
        _citaRepository = citaRepository;
        _historialClinicoClient = historialClinicoClient;
    }

    public async Task<GetCitaDto?> Handle(
        EjecutarFlujoCitaCommand request,
        CancellationToken cancellationToken)
    {
        if (!Acciones.Contains(request.Accion))
            throw new ArgumentException($"La acción '{request.Accion}' no es válida.");

        var cita = await _citaRepository.GetByIdAsync(request.CitaID);
        if (cita is null)
            return null;

        if (request.MedicoIDToken is > 0 && cita.MedicoID != request.MedicoIDToken.Value)
            throw new UnauthorizedAccessException(
                $"El doctor autenticado no puede atender la cita #{cita.CitaID}.");

        var estado = Enum.IsDefined(typeof(EstadoCitaEnum), cita.EstadoCitaID)
            ? (EstadoCitaEnum)cita.EstadoCitaID
            : EstadoCitaEnum.Agendada;

        var accion = request.Accion;
        var ahora = DateTime.UtcNow;
        var tipoEvento = accion;
        var descripcion = string.Empty;

        switch (accion)
        {
            case "Llegada":
                ExigirEstado(estado, EstadoCitaEnum.Agendada, EstadoCitaEnum.Citada);
                cita.PacienteLlegado = true;
                cita.FechaLlegada = ahora;
                cita.EnConsulta = false;
                cita.PacienteAusente = false;
                if (estado == EstadoCitaEnum.Agendada)
                    cita.EstadoCitaID = (int)EstadoCitaEnum.Citada;
                descripcion = $"Paciente de la cita #{cita.CitaID} en sala de espera.";
                tipoEvento = "PacienteEnSalaEspera";
                break;

            case "NoLlego":
            case "Ausentado":
                ExigirEstado(estado, EstadoCitaEnum.Agendada, EstadoCitaEnum.Citada,
                    EstadoCitaEnum.PendienteResultados);
                cita.PacienteAusente = true;
                cita.PacienteLlegado = false;
                cita.EnConsulta = false;
                cita.EstadoCitaID = (int)EstadoCitaEnum.Cancelada;
                var motivoAusencia = string.IsNullOrWhiteSpace(request.Motivo)
                    ? "Paciente ausentado"
                    : request.Motivo.Trim();
                cita.Motivo = motivoAusencia;
                descripcion = $"Cita #{cita.CitaID} cancelada: {motivoAusencia}.";
                tipoEvento = "PacienteAusente";
                break;

            case "EnConsulta":
                ExigirEstado(estado, EstadoCitaEnum.Citada, EstadoCitaEnum.PendienteResultados);
                if (!cita.PacienteLlegado)
                    throw new InvalidOperationException(
                        "Recepción debe marcar la llegada del paciente antes de iniciar la consulta.");
                cita.EnConsulta = true;
                cita.FechaInicioConsulta = ahora;
                cita.PacienteAusente = false;
                descripcion = $"Consulta iniciada en la cita #{cita.CitaID}.";
                break;

            case "Concluida":
                ExigirEstado(estado, EstadoCitaEnum.Citada, EstadoCitaEnum.PendienteResultados);
                if (!cita.EnConsulta)
                    throw new InvalidOperationException(
                        "La cita debe estar EN CONSULTA antes de cerrarla.");
                cita.EstadoCitaID = (int)EstadoCitaEnum.Concluida;
                // Cerrar la consulta también cierra la ventana de emisión de receta.
                cita.EnConsulta = false;
                descripcion = $"Cita #{cita.CitaID} concluida.";
                break;

            case "PendienteResultados":
                ExigirEstado(estado, EstadoCitaEnum.Citada, EstadoCitaEnum.PendienteResultados);
                if (!cita.EnConsulta)
                    throw new InvalidOperationException(
                        "La cita debe estar EN CONSULTA antes de dejarla pendiente de resultados.");
                cita.EstadoCitaID = (int)EstadoCitaEnum.PendienteResultados;
                cita.EnConsulta = false;
                descripcion = $"Cita #{cita.CitaID} pendiente de resultados.";
                break;

            case "Reagendar":
                ExigirEstado(estado, EstadoCitaEnum.Agendada, EstadoCitaEnum.Citada,
                    EstadoCitaEnum.PendienteResultados);
                if (request.NuevaFechaHoraInicio.HasValue)
                {
                    cita.FechaHoraInicio = request.NuevaFechaHoraInicio.Value;
                    cita.FechaHoraFin = request.NuevaFechaHoraFin ?? cita.FechaHoraFin;
                    cita.FechaHoraFin = HorarioCita.ObtenerFin(cita.FechaHoraInicio, cita.FechaHoraFin);
                    HorarioCita.AsegurarValido(cita.FechaHoraInicio, cita.FechaHoraFin);
                }
                cita.EstadoCitaID = (int)EstadoCitaEnum.Agendada;
                cita.PacienteLlegado = false;
                cita.FechaLlegada = null;
                cita.EnConsulta = false;
                cita.FechaInicioConsulta = null;
                cita.PacienteAusente = false;
                descripcion = string.IsNullOrWhiteSpace(request.Motivo)
                    ? $"Cita #{cita.CitaID} devuelta a recepción para reagendar."
                    : $"Cita #{cita.CitaID} devuelta a recepción. Motivo: {request.Motivo.Trim()}";
                break;
        }

        await _citaRepository.ActualizarCitaConDisponibilidadAsync(cita, cancellationToken);

        await _historialClinicoClient.RegistrarEventoAsync(new EventoHistorialRequest(
            PacienteID: cita.PacienteID,
            TipoEvento: tipoEvento,
            Descripcion: descripcion,
            EventKey: $"FLUJO:{cita.CitaID}:{accion}:{ahora:yyyyMMddHHmmss}",
            FechaEvento: ahora,
            CitaID: cita.CitaID,
            EstadoCitaID: cita.EstadoCitaID), cancellationToken);

        if (accion == "Concluida" &&
            !await _historialClinicoClient.ExisteAtencionAsync(cita.CitaID, cancellationToken))
        {
            var secuencia = await _historialClinicoClient
                .ObtenerSiguienteSecuenciaAtencionAsync(cita.CitaID, cancellationToken);

            await _historialClinicoClient.RegistrarEventoAsync(new EventoHistorialRequest(
                PacienteID: cita.PacienteID,
                TipoEvento: "AtencionRegistrada",
                Descripcion: $"Atención #{secuencia} registrada al concluir la cita #{cita.CitaID}.",
                EventKey: $"ATENCION:{cita.CitaID}:{secuencia}",
                FechaEvento: ahora,
                CitaID: cita.CitaID,
                EstadoCitaID: cita.EstadoCitaID,
                SecuenciaAtencion: secuencia), cancellationToken);
        }

        return cita.ToDto();
    }

    private static void ExigirEstado(
        EstadoCitaEnum actual,
        params EstadoCitaEnum[] permitidos)
    {
        if (!permitidos.Contains(actual))
            throw new InvalidOperationException(
                $"La acción no está disponible cuando la cita está {actual}.");
    }
}
