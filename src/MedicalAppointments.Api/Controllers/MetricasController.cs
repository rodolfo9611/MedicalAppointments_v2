using MedicalAppointments.Api.Observabilidad;
using MedicalAppointments.Persistence.Citas.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nuget.Security;
using Serilog;

namespace MedicalAppointments.Api.Controllers;

/// <summary>
/// Métricas operativas de solo lectura. Los conteos clínicos salen de CitasDB con Count().
/// erroresHoy y tiempoPromedioRespuestaMs vienen del historial SIMULADO - HISTORIAL DEMO
/// porque no existe una tabla real de errores ni de latencias.
/// </summary>
[ApiController]
[Route("api/admin")]
[Authorize(Policy = Policies.Admin)]
public sealed class MetricasController : ControllerBase
{
    private readonly CitasDbContext _db;
    private readonly IncidenteObservabilidadStore _incidentes;

    public MetricasController(CitasDbContext db, IncidenteObservabilidadStore incidentes)
    {
        _db = db;
        _incidentes = incidentes;
    }

    [HttpGet("metricas")]
    public async Task<IActionResult> Obtener(CancellationToken cancellationToken)
    {
        var hoy = DateTime.Today;
        var manana = hoy.AddDays(1);
        var citas = _db.Citas.AsNoTracking();
        var citasDeHoy = citas.Where(c => c.FechaHoraInicio >= hoy && c.FechaHoraInicio < manana);

        var citasHoy = await citasDeHoy.CountAsync(cancellationToken);
        var enEspera = await citasDeHoy.CountAsync(
            c => c.PacienteLlegado && !c.EnConsulta && !c.PacienteAusente, cancellationToken);
        var ausentados = await citasDeHoy.CountAsync(c => c.PacienteAusente, cancellationToken);
        var enEsperaResultados = await citasDeHoy.CountAsync(c => c.EstadoCitaID == 3, cancellationToken);
        var terminadas = await citasDeHoy.CountAsync(c => c.EstadoCitaID == 4, cancellationToken);

        var citasPorDoctor = await citas
            .GroupBy(c => new { c.MedicoID, c.NombreMedico })
            .Select(g => new
            {
                medicoId = g.Key.MedicoID,
                medico = string.IsNullOrWhiteSpace(g.Key.NombreMedico)
                    ? $"Médico {g.Key.MedicoID}"
                    : g.Key.NombreMedico,
                total = g.Count()
            })
            .OrderByDescending(x => x.total)
            .ThenBy(x => x.medicoId)
            .ToListAsync(cancellationToken);

        // SIMULADO - HISTORIAL DEMO: no hay tabla real de errores/latencias.
        var historial = _incidentes.ObtenerTodos();
        var erroresHoy = historial.Count(i =>
            i.Fecha.Date == hoy && i.Tipo.Equals("ERROR", StringComparison.OrdinalIgnoreCase));
        var tiempoPromedioRespuestaMs = historial.Count == 0
            ? 0
            : (long)Math.Round(historial.Average(i => i.DuracionMs));

        var traza = TraceHelper.Obtener(HttpContext);
        Log.Information(
            "Metricas consultadas CitasHoy {CitasHoy} EnEspera {EnEspera} ErroresHoy {ErroresHoy} TraceId {TraceId}",
            citasHoy, enEspera, erroresHoy, traza);

        return Ok(new
        {
            citasHoy,
            enEspera,
            ausentados,
            enEsperaResultados,
            terminadas,
            citasPorDoctor,
            erroresHoy,
            tiempoPromedioRespuestaMs,
            origen = new
            {
                clinicos = "SQL Server · CitasDB · Count() real",
                errores = "SIMULADO - HISTORIAL DEMO"
            }
        });
    }
}
