using System.Globalization;
using MediatR;
using MedicalAppointments.Reportes.Application.DTOs;
using MedicalAppointments.Reportes.Domain.Common;
using MedicalAppointments.Reportes.Domain.DTOs;
using MedicalAppointments.Reportes.Domain.Interfaces;
using MedicalAppointments.Reportes.Domain.Requests;
using Microsoft.Extensions.Logging;
using Nuget.Persistence.Common;

namespace MedicalAppointments.Reportes.Application.Queries.Dashboard;

/// <summary>
/// Compone el dashboard exclusivamente con datos obtenidos por HTTP de los otros microservicios.
/// </summary>
public sealed class GetDashboardQueryHandler : IRequestHandler<GetDashboardQuery, DashboardDto>
{
    private readonly IPacientesApiClient _pacientesClient;
    private readonly ICitasApiClient _citasClient;
    private readonly IRecetasApiClient _recetasClient;
    private readonly INotificacionesApiClient _notificacionesClient;
    private readonly ILogger<GetDashboardQueryHandler> _logger;

    /// <summary>Inicializa el handler con los clientes HTTP tipados.</summary>
    public GetDashboardQueryHandler(
        IPacientesApiClient pacientesClient,
        ICitasApiClient citasClient,
        IRecetasApiClient recetasClient,
        INotificacionesApiClient notificacionesClient,
        ILogger<GetDashboardQueryHandler> logger)
    {
        _pacientesClient = pacientesClient;
        _citasClient = citasClient;
        _recetasClient = recetasClient;
        _notificacionesClient = notificacionesClient;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<DashboardDto> Handle(GetDashboardQuery request, CancellationToken cancellationToken)
    {
        // Las citas guardan fechas locales; recetas y notificaciones guardan UTC.
        // Comparar todo contra DateTime.Today deja esos KPIs en cero cuando la zona
        // horaria local va detrás de UTC y ya pasó la medianoche UTC.
        var hoy = DateTime.Today;
        var finHoyExclusivo = hoy.AddDays(1);
        var hoyUtc = DateTime.UtcNow.Date;
        var finHoyUtcInclusivo = hoyUtc.AddDays(1).AddSeconds(-1);

        var totalPacientes = await SafeAsync(
            () => _pacientesClient.CountAsync(cancellationToken),
            nameof(DashboardDto.TotalPacientes), 0, cancellationToken);

        var citasAgendadas = await SafeAsync(
            () => _citasClient.CountDistinctAsync(EstadoCitaRead.Agendada, cancellationToken),
            nameof(DashboardDto.CitasAgendadas), 0, cancellationToken);

        var citasCitadas = await SafeAsync(
            () => _citasClient.CountDistinctAsync(EstadoCitaRead.Citada, cancellationToken),
            nameof(DashboardDto.CitasCitadas), 0, cancellationToken);

        var citasPendienteResultados = await SafeAsync(
            () => _citasClient.CountDistinctAsync(EstadoCitaRead.PendienteResultados, cancellationToken),
            nameof(DashboardDto.CitasPendienteResultados), 0, cancellationToken);

        var citasConcluidas = await SafeAsync(
            () => _citasClient.CountDistinctAsync(EstadoCitaRead.Concluida, cancellationToken),
            nameof(DashboardDto.CitasConcluidas), 0, cancellationToken);

        var citasCanceladas = await SafeAsync(
            () => _citasClient.CountDistinctAsync(EstadoCitaRead.Cancelada, cancellationToken),
            nameof(DashboardDto.CitasCanceladas), 0, cancellationToken);

        var citasHoy = await SafeAsync(
            () => _citasClient.CountDistinctTodayAsync(hoy, finHoyExclusivo, cancellationToken),
            nameof(DashboardDto.CitasHoy), 0, cancellationToken);

        var recetasEmitidas = await SafeAsync(
            () => _recetasClient.CountAsync(new RecetaFilterRequest { IncluirAnuladas = false }, cancellationToken),
            nameof(DashboardDto.RecetasEmitidas), 0, cancellationToken);

        var recetasHoy = await SafeAsync(
            () => _recetasClient.CountAsync(new RecetaFilterRequest
            {
                FechaDesde = hoyUtc,
                FechaHasta = finHoyUtcInclusivo,
                IncluirAnuladas = false
            }, cancellationToken),
            nameof(DashboardDto.RecetasHoy), 0, cancellationToken);

        var stats = await SafeAsync<NotificacionStatsDto?>(
            () => _notificacionesClient.GetStatsAsync(cancellationToken),
            "Notificaciones.Stats", null, cancellationToken);

        var notificacionesGeneradas = stats?.TotalNotificaciones ?? await SafeAsync(
            () => _notificacionesClient.CountAsync(new NotificacionFilterRequest(), cancellationToken),
            nameof(DashboardDto.NotificacionesGeneradas), 0, cancellationToken);

        var notificacionesHoy = await SafeAsync(
            () => _notificacionesClient.CountAsync(new NotificacionFilterRequest
            {
                FechaDesde = hoyUtc,
                FechaHasta = finHoyUtcInclusivo
            }, cancellationToken),
            nameof(DashboardDto.NotificacionesHoy), 0, cancellationToken);

        // Las gráficas del dashboard son agregados: Admin las consulta sin recibir
        // el detalle clínico de citas, historias ni recetas.
        var citasParaTendencia = await SafeAsync<PagedDto<List<CitaReadDto>>?>(
            () => _citasClient.GetPagedAsync(new CitaFilterRequest { PageNumber = 1, PageSize = 5000 }, cancellationToken),
            "Dashboard.Tendencia.Citas", null, cancellationToken);
        var recetasParaTendencia = await SafeAsync<PagedDto<List<RecetaReadDto>>?>(
            () => _recetasClient.GetPagedAsync(new RecetaFilterRequest { PageNumber = 1, PageSize = 5000, IncluirAnuladas = false }, cancellationToken),
            "Dashboard.Tendencia.Recetas", null, cancellationToken);

        return new DashboardDto
        {
            TotalPacientes = totalPacientes,
            CitasAgendadas = citasAgendadas,
            CitasCitadas = citasCitadas,
            CitasPendienteResultados = citasPendienteResultados,
            CitasConcluidas = citasConcluidas,
            CitasCanceladas = citasCanceladas,
            RecetasEmitidas = recetasEmitidas,
            NotificacionesGeneradas = notificacionesGeneradas,
            CitasHoy = citasHoy,
            RecetasHoy = recetasHoy,
            NotificacionesHoy = notificacionesHoy,
            TendenciaSemanal = ConstruirTendencia(7, mensual: false, hoy, citasParaTendencia?.Data, recetasParaTendencia?.Data),
            TendenciaMensual = ConstruirTendencia(6, mensual: true, hoy, citasParaTendencia?.Data, recetasParaTendencia?.Data),
            DesgloseCanales = (stats?.DesgloseCanales ?? new())
                .Select(c => new DashboardCanalDto { Canal = c.Canal, Cantidad = c.Cantidad })
                .ToList()
        };
    }

    private static List<DashboardTendenciaDto> ConstruirTendencia(
        int cantidad,
        bool mensual,
        DateTime hoy,
        List<CitaReadDto>? citas,
        List<RecetaReadDto>? recetas)
    {
        var cultura = CultureInfo.GetCultureInfo("es-ES");
        var fechas = Enumerable.Range(0, cantidad)
            .Select(i =>
            {
                var fecha = mensual
                    ? hoy.AddMonths(-(cantidad - 1 - i))
                    : hoy.AddDays(-(cantidad - 1 - i));
                return mensual ? new DateTime(fecha.Year, fecha.Month, 1) : fecha;
            })
            .ToList();

        var puntos = fechas.Select(fecha =>
        {
            var etiqueta = fecha.ToString(mensual ? "MMM" : "ddd", cultura).TrimEnd('.');
            return new DashboardTendenciaDto
            {
                Etiqueta = etiqueta.Length == 0
                    ? etiqueta
                    : char.ToUpperInvariant(etiqueta[0]) + etiqueta[1..].ToLowerInvariant()
            };
        }).ToList();

        var indice = new Dictionary<string, int>();
        for (var i = 0; i < fechas.Count; i++)
        {
            indice[fechas[i].ToString(mensual ? "yyyy-MM" : "yyyy-MM-dd", cultura)] = i;
        }

        foreach (var cita in citas ?? new())
        {
            var clave = cita.FechaHoraInicio.ToString(mensual ? "yyyy-MM" : "yyyy-MM-dd", cultura);
            if (indice.TryGetValue(clave, out var pos))
            {
                puntos[pos].Citas++;
            }
        }

        foreach (var receta in recetas ?? new())
        {
            var fecha = receta.FechaEmision.Kind == DateTimeKind.Utc
                ? receta.FechaEmision.ToLocalTime()
                : receta.FechaEmision;
            var clave = fecha.ToString(mensual ? "yyyy-MM" : "yyyy-MM-dd", cultura);
            if (indice.TryGetValue(clave, out var pos))
            {
                puntos[pos].Recetas++;
            }
        }

        return puntos;
    }

    private async Task<T> SafeAsync<T>(Func<Task<T>> action, string metrica, T fallback, CancellationToken cancellationToken)
    {
        try
        {
            return await action();
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No fue posible obtener la métrica {Metrica} del dashboard desde los servicios remotos.", metrica);
            return fallback;
        }
    }
}
