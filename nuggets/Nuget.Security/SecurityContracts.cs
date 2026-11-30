using System.Security.Cryptography;
using System.Text;

namespace Nuget.Security;

/// <summary>Roles soportados por la clínica. Medico es el código técnico del rol Doctor.</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Medico = "Medico";
    public const string Doctor = Medico;
    public const string Recepcionista = "Recepcionista";
    public const string Servicio = "Servicio";
}

/// <summary>Nombres de las políticas registradas en todas las APIs.</summary>
public static class Policies
{
    public const string Admin = "Admin";
    public const string Medico = "Medico";
    public const string Recepcionista = "Recepcionista";

    /// <summary>Impresión de recetas: admin (superusuario), doctor y recepción.</summary>
    public const string ImpresionRecetas = "ImpresionRecetas";

    /// <summary>Agenda completa: admin (superusuario), médico, recepción y servicio.</summary>
    public const string GestionCitas = "GestionCitas";

    /// <summary>Datos de pacientes: admin (superusuario), médico, recepción y servicio.</summary>
    public const string Clinico = "Clinico";

    public const string Cualquiera = "Cualquiera";
}

/// <summary>Configuración JWT compartida por todas las APIs.</summary>
public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "MediCareHub";
    public string Audience { get; set; } = "MediCareHub.Client";
    public int ExpiryMinutes { get; set; } = 480;

    public byte[] KeyBytes => Encoding.UTF8.GetBytes(Key);
}

/// <summary>Usuario de demostración leído desde appsettings (nunca contraseña en texto plano).</summary>
public sealed class DemoUserConfig
{
    public string Usuario { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;

    /// <summary>Roles efectivos. Si se omite, se usa Rol como compatibilidad.</summary>
    public string[]? Roles { get; set; }

    /// <summary>Identificador del médico cuando el usuario tiene el rol Doctor.</summary>
    public int? MedicoID { get; set; }

    public bool Activo { get; set; } = true;
    public string Salt { get; set; } = string.Empty;
    public string Hash { get; set; } = string.Empty;
}

/// <summary>PBKDF2-SHA256 compatible con los hashes generados para la demo.</summary>
public static class PasswordHasher
{
    public const int Iteraciones = 100000;
    private const int TamanoHash = 32;

    public static string Derivar(string contrasena, string saltHex)
    {
        var salt = Convert.FromHexString(saltHex);
        var bytes = Rfc2898DeriveBytes.Pbkdf2(
            contrasena,
            salt,
            Iteraciones,
            HashAlgorithmName.SHA256,
            TamanoHash);
        return Convert.ToHexString(bytes);
    }

    public static bool Verificar(string contrasena, string saltHex, string hashEsperadoHex)
    {
        var derivado = Derivar(contrasena, saltHex);
        var esperado = hashEsperadoHex.Replace("0x", string.Empty);
        if (derivado.Length != esperado.Length) return false;

        return CryptographicOperations.FixedTimeEquals(
            Convert.FromHexString(derivado),
            Convert.FromHexString(esperado));
    }
}
