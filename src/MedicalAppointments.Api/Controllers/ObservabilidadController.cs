using MedicalAppointments.Api.Observabilidad;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nuget.Security;
using Serilog;

namespace MedicalAppointments.Api.Controllers;

/// <summary>
/// Consultas de solo lectura al historial de incidentes SIMULADO - HISTORIAL DEMO.
/// No hay endpoints de escritura ni botones para provocar fallos en vivo.
/// </summary>
[ApiController]
[Route("api/observabilidad")]
[Authorize(Policy = Policies.Admin)]
public sealed class ObservabilidadController : ControllerBase
{
    private readonly IncidenteObservabilidadStore _store;

    public ObservabilidadController(IncidenteObservabilidadStore store) => _store = store;

    /// <summary>Lista completa con filtros opcionales por tipo, modulo y estado.</summary>
    [HttpGet("incidentes")]
    public IActionResult Listar(
        [FromQuery] string? tipo = null,
        [FromQuery] string? modulo = null,
        [FromQuery] string? estado = null)
    {
        var traza = TraceHelper.Obtener(HttpContext);
        Log.Information(
            "Consulta historial simulado Tipo {Tipo} Modulo {Modulo} Estado {Estado} TraceId {TraceId}",
            tipo ?? "TODOS", modulo ?? "TODOS", estado ?? "TODOS", traza);

        return Ok(_store.ObtenerFiltrados(tipo, modulo, estado));
    }

    /// <summary>Detalle de un incidente con traza Angular -> API -> BD.</summary>
    [HttpGet("incidentes/{id:int}")]
    public IActionResult Detalle(int id)
    {
        var incidente = _store.ObtenerPorId(id);
        if (incidente is null) return NotFound();

        Log.Information(
            "Consulta detalle simulado IncidenteId {IncidenteId} TraceId {TraceId}",
            id, TraceHelper.Obtener(HttpContext));

        return Ok(incidente);
    }

    /// <summary>totales, resueltos, promedio de resolucion y modulo con mas errores.</summary>
    [HttpGet("resumen")]
    public IActionResult Resumen()
    {
        Log.Information("Consulta resumen simulado TraceId {TraceId}", TraceHelper.Obtener(HttpContext));
        return Ok(_store.ObtenerResumen());
    }
}
