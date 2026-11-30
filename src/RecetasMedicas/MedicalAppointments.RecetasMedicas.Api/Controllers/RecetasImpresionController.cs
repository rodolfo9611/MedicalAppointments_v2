using MediatR;
using MedicalAppointments.RecetasMedicas.Application.Queries.GetRecetaImprimible;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Nuget.Security;

namespace MedicalAppointments.RecetasMedicas.Api.Controllers;

/// <summary>
/// Impresión de recetas. Está separada del resto de consultas para que recepción
/// pueda imprimir una receta sin acceder al historial clínico ni a los datos completos.
/// </summary>
[ApiController]
[Route("api/RecetasMedicas")]
[Authorize(Policy = Policies.ImpresionRecetas)]
[Produces("text/html")]
public sealed class RecetasImpresionController : ControllerBase
{
    private readonly IMediator _mediator;

    /// <summary>Inicializa el controlador con el mediador de MediatR.</summary>
    /// <param name="mediator">Mediador de la aplicación.</param>
    public RecetasImpresionController(IMediator mediator) => _mediator = mediator;

    /// <summary>Devuelve el documento HTML listo para imprimir.</summary>
    [HttpGet("{id:long}/imprimible")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetImprimible(long id, CancellationToken cancellationToken = default)
    {
        var html = await _mediator.Send(new GetRecetaImprimibleQuery(id), cancellationToken);
        if (html is null)
            return NotFound();

        return Content(html, "text/html");
    }
}
