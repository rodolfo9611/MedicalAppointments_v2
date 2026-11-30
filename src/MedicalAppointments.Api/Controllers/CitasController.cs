using System.Security.Claims;
using MediatR;
using MedicalAppointments.Api.Observabilidad;
using MedicalAppointments.Core.Citas.Commands.CreateCita;
using MedicalAppointments.Core.Citas.Commands.CreateCitas;
using MedicalAppointments.Core.Citas.Commands.DeleteCita;
using MedicalAppointments.Core.Citas.Commands.EjecutarFlujoCita;
using MedicalAppointments.Core.Citas.Commands.EliminarDocumentoClinico;
using MedicalAppointments.Core.Citas.Commands.SubirDocumentoClinico;
using MedicalAppointments.Core.Citas.Commands.UpdateCita;
using MedicalAppointments.Core.Citas.Common;
using MedicalAppointments.Core.Citas.DTOs;
using MedicalAppointments.Core.Citas.Queries.DescargarDocumentoClinico;
using MedicalAppointments.Core.Citas.Queries.GetCitaById;
using MedicalAppointments.Core.Citas.Queries.GetDocumentosClinicos;
using MedicalAppointments.Core.Citas.Queries.GetCitaOneBy;
using MedicalAppointments.Core.Citas.Queries.GetCitas;
using MedicalAppointments.Core.Citas.Queries.GetCitasPaged;
using MedicalAppointments.Domain.Citas.DTOs;
using MedicalAppointments.Domain.Citas.Exceptions;
using MedicalAppointments.Domain.Citas.Interfaces;
using MedicalAppointments.Persistence.Citas.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nuget.Persistence.Common;
using Nuget.Security;
using Serilog;

namespace MedicalAppointments.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
// Admin es superusuario: agenda completa, flujo clínico y números en Reportes/Dashboard.
[Authorize(Policy = Policies.GestionCitas)]
public class CitasController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICitaRepository _citaRepository;
    private readonly CitasDbContext _db;

    public CitasController(IMediator mediator, ICitaRepository citaRepository, CitasDbContext db)
    {
        _mediator = mediator;
        _citaRepository = citaRepository;
        _db = db;
    }

    /// <summary>Devuelve los bloques de 30 minutos libres para el médico y la fecha solicitados.</summary>
    [HttpGet("disponibilidad")]
    [Authorize(Policy = Policies.Recepcionista)]
    public async Task<IActionResult> ObtenerDisponibilidad(
        [FromQuery] int medicoID,
        [FromQuery] DateTime fecha,
        CancellationToken cancellationToken)
    {
        if (medicoID <= 0 || fecha == default)
            return BadRequest(new { message = "MedicoID y fecha son obligatorios." });

        var intervalos = await _citaRepository.ObtenerIntervalosOcupadosAsync(medicoID, fecha, cancellationToken);
        var ahora = DateTime.Now;
        var slots = new List<object>();

        for (var minuto = 8 * 60; minuto + HorarioCita.MinutosBloque <= 18 * 60; minuto += HorarioCita.MinutosBloque)
        {
            var inicio = fecha.Date.AddMinutes(minuto);
            var fin = inicio.AddMinutes(HorarioCita.MinutosBloque);
            var libre = inicio > ahora && !intervalos.Any(i => inicio < i.Fin && fin > i.Inicio);

            slots.Add(new
            {
                hora = inicio.ToString("HH:mm"),
                disponible = libre
            });
        }

        return Ok(new { medicoID, fecha = fecha.ToString("yyyy-MM-dd"), slots });
    }

    /// <summary>Valida jornada, bloques, fecha futura y solapes antes de confirmar una cita.</summary>
    [HttpPost("validar-horario")]
    [Authorize(Policy = Policies.Recepcionista)]
    public async Task<IActionResult> ValidarHorario(
        [FromBody] ValidarHorarioCitaRequest request,
        CancellationToken cancellationToken)
    {
        if (request is null || request.MedicoID <= 0)
            return BadRequest(new { message = "MedicoID es obligatorio." });

        var resultado = HorarioCita.Validar(request.FechaHoraInicio, request.FechaHoraFin);
        if (!resultado.Valido) return Ok(resultado);

        var fin = HorarioCita.ObtenerFin(request.FechaHoraInicio, request.FechaHoraFin);
        var ocupado = await _citaRepository.ExisteSolapamientoAsync(
            request.MedicoID, request.FechaHoraInicio, fin, null, cancellationToken);

        return Ok(ocupado
            ? new ResultadoHorario(false, "El médico ya tiene una cita en ese horario. Seleccione otro espacio disponible.", "ocupado")
            : resultado);
    }

    /// <summary>
    /// Consulta el listado completo de citas como DTOs con estado legible y datos maestros.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var citas = await _mediator.Send(new GetCitasQuery());
        return Ok(await FiltrarPorDoctorAsync(citas));
    }

    /// <summary>Consulta una cita específica por su identificador.</summary>
    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id)
    {
        var cita = await _mediator.Send(new GetCitaByIdQuery(id));
        if (cita is null)
            return NotFound();

        if (!await PuedeVerCitaAsync(cita))
            return NotFound();

        return Ok(cita);
    }

    /// <summary>Consulta citas con paginación genérica, filtro dinámico y OrderBy dinámico.</summary>
    [HttpGet("paged")]
    public async Task<IActionResult> GetPaged([FromQuery] GetCitasPagedQuery query)
    {
        if (query.PageNumber < 1 || query.PageSize < 1)
            return BadRequest(new HttpResponse<object> { Success = false, Message = "pageNumber y pageSize deben ser mayores o iguales a 1." });

        var result = await _mediator.Send(query);
        if (!result.Success)
            return BadRequest(result);

        if (EsDoctorPuro && result.Data?.Data is not null)
        {
            var medicoId = await ObtenerMedicoIDTokenAsync();
            var propias = medicoId.HasValue
                ? result.Data.Data.Where(c => c.MedicoID == medicoId.Value).ToList()
                : new List<GetCitaDto>();

            result.Data.Data = propias;
            result.Data.TotalRecords = propias.Count;
            result.Data.TotalPage = query.PageSize > 0
                ? (int)Math.Ceiling(propias.Count / (double)query.PageSize)
                : 0;
        }

        return Ok(result);
    }

    /// <summary>Consulta una cita con filtrado genérico tipo expresión (GetOneBy).</summary>
    [HttpGet("one")]
    public async Task<IActionResult> GetOneBy([FromQuery] string filter)
    {
        if (string.IsNullOrWhiteSpace(filter))
            return BadRequest(new HttpResponse<object> { Success = false, Message = "El filtro es obligatorio." });

        var result = await _mediator.Send(new GetCitaOneByQuery(filter));
        if (!result.Success)
            return BadRequest(result);

        if (result.Data is null)
            return NotFound(result);

        if (!await PuedeVerCitaAsync(result.Data))
            return NotFound(result);

        return Ok(result);
    }

    /// <summary>
    /// Abre un nuevo proceso médico. Solo debe usarse cuando exista un motivo de consulta independiente;
    /// reprogramaciones, revisiones, cirugías y recetas evolucionan el mismo CitaID mediante PUT.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = Policies.Recepcionista)]
    public async Task<IActionResult> Create([FromBody] CreateCitaCommand command)
    {
        // El auditado viene del token; nunca se confía en el valor enviado por el cliente.
        command = command with { UsuarioCreacionID = await ObtenerUsuarioCreacionIDAsync() };

        try
        {
            var newId = await _mediator.Send(command);
            Log.Information(
                "Usuario {Usuario} Rol {Rol} creó cita {CitaId} Doctor {DoctorId} TraceId {TraceId}",
                ObtenerNombreUsuarioToken() ?? "desconocido", RolToken(), newId, command.MedicoID, TraceId());
            return CreatedAtAction(nameof(GetById), new { id = newId }, new { CitaID = newId });
        }
        catch (ConflictoHorarioException ex)
        {
            Log.Warning(ex, "Conflicto en {Endpoint} TraceId {TraceId}", Request.Path.Value ?? "desconocido", TraceId());
            return Conflict(new HttpResponse<object> { Success = false, Message = ex.Message });
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            Log.Error(ex, "Error en {Endpoint} TraceId {TraceId}", Request.Path.Value ?? "desconocido", TraceId());
            return BadRequest(new HttpResponse<object> { Success = false, Message = ex.Message });
        }
    }

    /// <summary>Crea un rango de citas independientes con un único guardado (AddRange).</summary>
    [HttpPost("range")]
    [Authorize(Policy = Policies.Recepcionista)]
    public async Task<IActionResult> CreateRange([FromBody] CreateCitasCommand command)
    {
        if (command.Citas is null || command.Citas.Count == 0)
            return BadRequest(new HttpResponse<object> { Success = false, Message = "La lista de citas no puede estar vacía." });

        try
        {
            var total = await _mediator.Send(command);
            return Ok(new HttpResponse<int> { Success = true, Message = "Rango de citas guardado correctamente.", Data = total });
        }
        catch (ConflictoHorarioException ex)
        {
            Log.Warning(ex, "Conflicto en {Endpoint} TraceId {TraceId}", Request.Path.Value ?? "desconocido", TraceId());
            return Conflict(new HttpResponse<object> { Success = false, Message = ex.Message });
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            Log.Error(ex, "Error en {Endpoint} TraceId {TraceId}", Request.Path.Value ?? "desconocido", TraceId());
            return BadRequest(new HttpResponse<object> { Success = false, Message = ex.Message });
        }
    }

    /// <summary>
    /// Evoluciona el mismo proceso médico: registra atención secuencial, reprograma dentro de
    /// PendienteResultados y cambia al estado clínico correspondiente sin crear otra cita.
    /// </summary>
    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateCitaDto datos)
    {
        if (id <= 0)
            return BadRequest(new HttpResponse<object> { Success = false, Message = "El CitaID debe ser mayor a 0." });

        var acceso = await VerificarPropiedadAsync(id);
        if (acceso is not null) return acceso;

        try
        {
            var cita = await _mediator.Send(new UpdateCitaCommand(id, datos));
            if (cita is null)
                return NotFound();

            Log.Information(
                "Doctor {Doctor} cambió cita {CitaId} a {Estado} TraceId {TraceId}",
                NombreDoctorToken(), id, cita.Estado, TraceId());
            return NoContent();
        }
        catch (ConflictoHorarioException ex)
        {
            Log.Warning(ex, "Conflicto en {Endpoint} TraceId {TraceId}", Request.Path.Value ?? "desconocido", TraceId());
            return Conflict(new HttpResponse<object> { Success = false, Message = ex.Message });
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            Log.Error(ex, "Error en {Endpoint} TraceId {TraceId}", Request.Path.Value ?? "desconocido", TraceId());
            return BadRequest(new HttpResponse<object> { Success = false, Message = ex.Message });
        }
    }

    /// <summary>Cancela lógicamente una cita conservando su CitaID y su historial clínico.</summary>
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        if (id <= 0)
            return BadRequest(new HttpResponse<object> { Success = false, Message = "El CitaID debe ser mayor a 0." });

        var acceso = await VerificarPropiedadAsync(id);
        if (acceso is not null) return acceso;

        try
        {
            var eliminada = await _mediator.Send(new DeleteCitaCommand(id));
            if (!eliminada)
                return NotFound();

            return NoContent();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            Log.Error(ex, "Error en {Endpoint} TraceId {TraceId}", Request.Path.Value ?? "desconocido", TraceId());
            return BadRequest(new HttpResponse<object> { Success = false, Message = ex.Message });
        }
    }

    /// <summary>
    /// Ejecuta una acción del flujo clínico sin crear nuevos estados: llegada,
    /// no llegó, en consulta, concluida, pendiente de resultados, ausente o reagendar.
    /// </summary>
    [HttpPost("{id:long}/flujo")]
    public async Task<IActionResult> EjecutarFlujo(
        long id,
        [FromBody] FlujoCitaRequest request,
        CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Accion))
            return BadRequest(new HttpResponse<object> { Success = false, Message = "La acción es obligatoria." });

        var superusuario = User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Servicio);
        var recepcion = superusuario || User.IsInRole(Roles.Recepcionista);
        var doctor = superusuario || User.IsInRole(Roles.Medico);
        var accionRecepcion = request.Accion.Equals("Llegada", StringComparison.OrdinalIgnoreCase) ||
                              request.Accion.Equals("NoLlego", StringComparison.OrdinalIgnoreCase);

        if (accionRecepcion ? !recepcion : !doctor)
            return Forbid();

        int? medicoId = null;
        if (!accionRecepcion)
        {
            medicoId = await ObtenerMedicoIDTokenAsync();
            // Admin no tiene MedicoID: actúa sobre la cita indicada sin filtro de propiedad.
            if (!medicoId.HasValue && !superusuario)
                return Forbid();
        }

        try
        {
            var cita = await _mediator.Send(new EjecutarFlujoCitaCommand(
                id,
                request.Accion,
                request.Motivo,
                request.NuevaFechaHoraInicio,
                request.NuevaFechaHoraFin,
                medicoId), cancellationToken);

            if (cita is null) return NotFound();

            Log.Information(
                "Doctor {Doctor} cambió cita {CitaId} a {Estado} TraceId {TraceId} Accion {Accion}",
                NombreDoctorToken(), id, cita.Estado, TraceId(), request.Accion);
            return Ok(cita);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ConflictoHorarioException ex)
        {
            Log.Warning(ex, "Conflicto en {Endpoint} TraceId {TraceId}", Request.Path.Value ?? "desconocido", TraceId());
            return Conflict(new HttpResponse<object> { Success = false, Message = ex.Message });
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            Log.Error(ex, "Error en {Endpoint} TraceId {TraceId}", Request.Path.Value ?? "desconocido", TraceId());
            return BadRequest(new HttpResponse<object> { Success = false, Message = ex.Message });
        }
    }

    /// <summary>Lista los documentos clínicos adjuntos a una cita, sin incluir el contenido binario.</summary>
    [HttpGet("{citaId:long}/documentos")]
    [Authorize(Policy = Policies.Medico)]
    [ProducesResponseType(typeof(List<DocumentoClinicoDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDocumentos(long citaId)
    {
        var acceso = await VerificarPropiedadAsync(citaId);
        if (acceso is not null) return acceso;

        var documentos = await _mediator.Send(new GetDocumentosClinicosQuery(citaId));
        return Ok(documentos);
    }

    /// <summary>
    /// Permite al médico adjuntar un resultado de examen u otro documento clínico a la cita.
    /// El archivo se guarda en CitasDB; se aceptan PDF, imágenes, Word y TXT hasta 10 MB.
    /// </summary>
    [HttpPost("{citaId:long}/documentos")]
    [Authorize(Policy = Policies.Medico)]
    [ProducesResponseType(typeof(HttpResponse<DocumentoClinicoDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> SubirDocumento(
        long citaId,
        [FromForm] IFormFile archivo,
        [FromForm] string? categoria = null,
        [FromForm] string? descripcion = null,
        [FromForm] string? nombreMedico = null)
    {
        if (archivo is null || archivo.Length == 0)
            return BadRequest(new HttpResponse<object> { Success = false, Message = "Seleccione un archivo válido." });

        var acceso = await VerificarPropiedadAsync(citaId);
        if (acceso is not null) return acceso;

        using var stream = new MemoryStream();
        await archivo.CopyToAsync(stream);

        try
        {
            var documento = await _mediator.Send(new SubirDocumentoClinicoCommand(
                citaId,
                archivo.FileName,
                archivo.ContentType,
                categoria ?? "ResultadoExamen",
                descripcion,
                stream.ToArray(),
                nombreMedico,
                await ObtenerUsuarioCreacionIDAsync()));

            if (documento is null)
                return NotFound();

            return StatusCode(StatusCodes.Status201Created,
                new HttpResponse<DocumentoClinicoDto>
                {
                    Success = true,
                    Message = "Documento clínico cargado correctamente.",
                    Data = documento
                });
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            Log.Error(ex, "Error en {Endpoint} TraceId {TraceId}", Request.Path.Value ?? "desconocido", TraceId());
            return BadRequest(new HttpResponse<object> { Success = false, Message = ex.Message });
        }
    }

    /// <summary>Descarga el archivo original de un documento clínico.</summary>
    [HttpGet("documentos/{documentoId:long}/descargar")]
    [Authorize(Policy = Policies.Medico)]
    public async Task<IActionResult> DescargarDocumento(long documentoId)
    {
        var documento = await _mediator.Send(new DescargarDocumentoClinicoQuery(documentoId));
        if (documento is null)
            return NotFound();

        return File(documento.Value.Contenido,
            string.IsNullOrWhiteSpace(documento.Value.TipoContenido) ? "application/octet-stream" : documento.Value.TipoContenido,
            documento.Value.NombreArchivo);
    }

    /// <summary>Elimina un documento clínico adjunto.</summary>
    [HttpDelete("documentos/{documentoId:long}")]
    [Authorize(Policy = Policies.Medico)]
    public async Task<IActionResult> EliminarDocumento(long documentoId)
    {
        var eliminado = await _mediator.Send(new EliminarDocumentoClinicoCommand(documentoId));
        return eliminado ? NoContent() : NotFound();
    }

    private bool EsDoctorPuro =>
        User.IsInRole(Roles.Medico) &&
        !User.IsInRole(Roles.Servicio) &&
        !User.IsInRole(Roles.Recepcionista);

    private string? ObtenerNombreUsuarioToken() =>
        User.FindFirst("sub")?.Value ??
        User.FindFirst(ClaimTypes.NameIdentifier)?.Value ??
        User.Identity?.Name;

    private async Task<int?> ObtenerMedicoIDTokenAsync()
    {
        var claim = User.FindFirst("medicoId")?.Value;
        if (int.TryParse(claim, out var claimId) && claimId > 0)
            return claimId;

        var nombre = ObtenerNombreUsuarioToken()?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(nombre))
            return null;

        return await _db.Usuarios
            .AsNoTracking()
            .Where(u => u.NombreUsuario == nombre && u.Activo)
            .Select(u => u.MedicoID)
            .FirstOrDefaultAsync();
    }

    private async Task<List<GetCitaDto>> FiltrarPorDoctorAsync(IEnumerable<GetCitaDto> citas)
    {
        if (!EsDoctorPuro)
            return citas.ToList();

        var medicoId = await ObtenerMedicoIDTokenAsync();
        return medicoId.HasValue
            ? citas.Where(c => c.MedicoID == medicoId.Value).ToList()
            : new List<GetCitaDto>();
    }

    private async Task<bool> PuedeVerCitaAsync(GetCitaDto cita)
    {
        if (!EsDoctorPuro)
            return true;

        var medicoId = await ObtenerMedicoIDTokenAsync();
        return medicoId.HasValue && cita.MedicoID == medicoId.Value;
    }

    private async Task<IActionResult?> VerificarPropiedadAsync(long citaId)
    {
        if (!EsDoctorPuro)
            return null;

        var cita = await _mediator.Send(new GetCitaByIdQuery(citaId));
        if (cita is null || !await PuedeVerCitaAsync(cita))
            return NotFound();

        return null;
    }

    private async Task<int?> ObtenerUsuarioCreacionIDAsync()
    {
        var nombre = ObtenerNombreUsuarioToken()?.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(nombre))
            return null;

        return await _db.Usuarios
            .AsNoTracking()
            .Where(u => u.NombreUsuario == nombre && u.Activo)
            .Select(u => (int?)u.UsuarioID)
            .FirstOrDefaultAsync();
    }

    private string RolToken() =>
        User.FindFirst("roles")?.Value?.Split(',', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()
        ?? User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Role)?.Value
        ?? "desconocido";

    private string NombreDoctorToken() =>
        User.FindFirst("nombre")?.Value ?? ObtenerNombreUsuarioToken() ?? "desconocido";

    private string TraceId() => TraceHelper.Obtener(HttpContext);
}

/// <summary>Cuerpo de una acción del flujo clínico ejecutada desde la agenda.</summary>
public sealed class FlujoCitaRequest
{
    public string Accion { get; set; } = string.Empty;
    public string? Motivo { get; set; }
    public DateTime? NuevaFechaHoraInicio { get; set; }
    public DateTime? NuevaFechaHoraFin { get; set; }
}

/// <summary>Cuerpo de la validación de horario invocada por la agenda.</summary>
public sealed class ValidarHorarioCitaRequest
{
    public int MedicoID { get; set; }
    public DateTime FechaHoraInicio { get; set; }
    public DateTime? FechaHoraFin { get; set; }
}
