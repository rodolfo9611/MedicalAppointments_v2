using MedicalAppointments.Api.Observabilidad;
using MedicalAppointments.Persistence.Citas.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nuget.Security;
using Serilog;

namespace MedicalAppointments.Api.Controllers;

/// <summary>
/// Login de demostración: valida contra la tabla Usuarios de SQL Server y emite un JWT firmado.
/// Los usuarios de appsettings solo siembran dicha tabla al arrancar.
/// </summary>
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly CitasDbContext _db;
    private readonly IConfiguration _configuration;
    private readonly JwtTokenService _tokens;

    public AuthController(CitasDbContext db, IConfiguration configuration, JwtTokenService tokens)
    {
        _db = db;
        _configuration = configuration;
        _tokens = tokens;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest? request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Usuario) || string.IsNullOrWhiteSpace(request.Contrasena))
        {
            Log.Warning("Login incompleto TraceId {TraceId}", TraceId());
            return BadRequest(new { message = "Ingrese usuario y contraseña." });
        }

        var nombreUsuario = request.Usuario.Trim().ToLowerInvariant();
        var usuario = await _db.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.NombreUsuario == nombreUsuario && u.Activo);

        if (usuario is null || !PasswordHasher.Verificar(request.Contrasena, usuario.Salt, usuario.ContrasenaHash))
        {
            Log.Warning("Login fallido Usuario {Usuario} TraceId {TraceId}", nombreUsuario, TraceId());
            return Unauthorized(new { message = "El usuario no existe o la contraseña es incorrecta." });
        }

        var roles = await _db.UsuarioRoles
            .AsNoTracking()
            .Where(ur => ur.UsuarioID == usuario.UsuarioID)
            .Select(ur => ur.RolCodigo)
            .ToListAsync();

        if (roles.Count == 0)
            roles.Add(usuario.Rol);

        var perfilesValidos = new[] { Roles.Admin, Roles.Medico, Roles.Recepcionista };
        roles = roles
            .Where(r => perfilesValidos.Contains(r, StringComparer.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (roles.Count == 0)
        {
            Log.Warning("Login sin perfil válido Usuario {Usuario} TraceId {TraceId}", nombreUsuario, TraceId());
            return Unauthorized(new { message = "El perfil configurado no es válido." });
        }

        // El primer rol de la respuesta es el perfil principal de la UI.
        var rolPrincipal = roles.OrderBy(r => Array.IndexOf(perfilesValidos, r)).First();

        var expira = DateTime.UtcNow.AddMinutes(
            _configuration.GetValue<int?>("Jwt:ExpiryMinutes") ?? 480);

        Log.Information(
            "Usuario {Usuario} Rol {Rol} inició sesión TraceId {TraceId}",
            usuario.NombreUsuario, rolPrincipal, TraceId());

        return Ok(new
        {
            token = _tokens.CrearTokenUsuario(
                usuario.NombreUsuario,
                usuario.Nombre,
                roles,
                usuario.MedicoID,
                expira),
            usuario = usuario.NombreUsuario,
            nombre = usuario.Nombre,
            rol = rolPrincipal,
            roles,
            medicoId = usuario.MedicoID,
            expira = new DateTimeOffset(expira).ToUnixTimeMilliseconds()
        });
    }

    private string TraceId() => TraceHelper.Obtener(HttpContext);
}

/// <summary>Cuerpo del login demo.</summary>
public sealed class LoginRequest
{
    public string Usuario { get; set; } = string.Empty;
    public string Contrasena { get; set; } = string.Empty;
}
