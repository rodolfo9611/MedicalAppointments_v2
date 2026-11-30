namespace Nuget.Persistence;

/// <summary>
/// Esquemas de la base de datos física CitasDB. El diseño unificado usa dos
/// esquemas: seguridad (identidad y roles) y clinica (el resto de entidades).
/// Los alias por dominio se conservan para no tocar los DbContext existentes.
/// Las FK entre tablas de clinica son restricciones de base de datos; si en el
/// futuro se separa el servicio, basta con eliminarlas sin cambiar columnas.
/// </summary>
public static class DatabaseSchemas
{
    public const string Seguridad = "seguridad";
    public const string Clinica = "clinica";

    public const string Catalogos = Clinica;
    public const string Citas = Clinica;
    public const string Pacientes = Clinica;
    public const string Notificaciones = Clinica;
    public const string Recetas = Clinica;
}
