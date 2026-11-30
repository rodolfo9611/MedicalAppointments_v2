using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;

namespace Nuget.Security;

/// <summary>Crea los tokens JWT usados por usuarios demo y por llamadas servicio-a-servicio.</summary>
public sealed class JwtTokenService
{
    private readonly JwtSettings _settings;

    public JwtTokenService(JwtSettings settings)
    {
        _settings = settings;
    }

    /// <summary>Compatibilidad con llamadas que todavía pasan un único rol.</summary>
    public string CrearTokenUsuario(string usuario, string nombre, string rol, DateTime expira) =>
        CrearTokenUsuario(usuario, nombre, new[] { rol }, null, expira);

    /// <summary>
    /// Emite un JWT con todos los roles del usuario y el MedicoID que le corresponde.
    /// El claim medicoId permite que cada microservicio aplique el filtro de propiedad
    /// sin depender de una consulta adicional ni de confiar en el cuerpo de la petición.
    /// </summary>
    public string CrearTokenUsuario(
        string usuario,
        string nombre,
        IEnumerable<string> roles,
        int? medicoId,
        DateTime expira)
    {
        var rolesLimpios = roles
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (rolesLimpios.Length == 0)
            throw new InvalidOperationException("El usuario debe tener al menos un rol.");

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario),
            new(JwtRegisteredClaimNames.UniqueName, usuario),
            new("nombre", nombre),
            new("roles", string.Join(",", rolesLimpios)),
            new(JwtRegisteredClaimNames.Iat, Epoch(DateTime.UtcNow).ToString(), ClaimValueTypes.Integer64)
        };

        claims.AddRange(rolesLimpios.Select(rol => new Claim(ClaimTypes.Role, rol)));
        if (medicoId is > 0)
            claims.Add(new Claim("medicoId", medicoId.Value.ToString()));

        return Escribir(claims, expira);
    }

    public string CrearTokenServicio()
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, "servicio-interno"),
            new Claim(ClaimTypes.Role, Roles.Servicio),
            new Claim(JwtRegisteredClaimNames.Iat, Epoch(DateTime.UtcNow).ToString(), ClaimValueTypes.Integer64)
        };

        return Escribir(claims, DateTime.UtcNow.AddMinutes(60));
    }

    private string Escribir(IEnumerable<Claim> claims, DateTime expira)
    {
        var credenciales = new SigningCredentials(
            new SymmetricSecurityKey(_settings.KeyBytes),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: expira,
            signingCredentials: credenciales);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static long Epoch(DateTime fecha) =>
        new DateTimeOffset(fecha).ToUnixTimeSeconds();
}
