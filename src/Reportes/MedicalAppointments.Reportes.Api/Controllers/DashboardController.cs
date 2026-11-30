using MediatR;
using MedicalAppointments.Reportes.Application.DTOs;
using MedicalAppointments.Reportes.Application.Queries.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nuget.Security;
using Serilog;

namespace MedicalAppointments.Reportes.Api.Controllers;

/// <summary>
/// Expone los indicadores agregados del negocio.
/// </summary>
[ApiController]
[Route("api/dashboard")]
[Authorize(Policy = Policies.Admin)]
public sealed class DashboardController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>Inicializa el controlador con el mediator de MediatR.</summary>
    public DashboardController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Obtiene el total de pacientes, conteos de citas por estado, recetas y notificaciones,
    /// además de los indicadores del día actual.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(DashboardDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardDto>> Get(CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(new GetDashboardQuery(), cancellationToken);

        Log.Information(
            "Dashboard consultado por Usuario {Usuario} Rol {Rol} TraceId {TraceId}",
            User.FindFirst("nombre")?.Value ?? User.FindFirst("sub")?.Value ?? "servicio-interno",
            User.FindFirst("roles")?.Value ?? "-",
            TraceId());

        return Ok(result);
    }

    private string TraceId()
    {
        if (HttpContext.Request.Headers.TryGetValue("X-Trace-Id", out var valor))
        {
            var traza = valor.ToString();
            if (!string.IsNullOrWhiteSpace(traza)) return traza;
        }

        return HttpContext.TraceIdentifier;
    }
}
