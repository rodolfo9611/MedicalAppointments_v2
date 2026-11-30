namespace MedicalAppointments.Core.Citas.Common;

/// <summary>Resultado de la validación de disponibilidad ejecutada en el servidor.</summary>
public sealed record ResultadoHorario(bool Valido, string Mensaje, string Motivo);

/// <summary>
/// Reglas únicas de agenda: jornada 08:00-18:00, bloques de 30 minutos,
/// fechas futuras y duración exacta del bloque.
/// </summary>
public static class HorarioCita
{
    public const int MinutosBloque = 30;
    private static readonly TimeSpan Apertura = TimeSpan.FromHours(8);
    private static readonly TimeSpan Cierre = TimeSpan.FromHours(18);

    public static DateTime ObtenerFin(DateTime inicio, DateTime? fin) =>
        fin ?? inicio.AddMinutes(MinutosBloque);

    public static ResultadoHorario Validar(DateTime inicio, DateTime? fin)
    {
        if (inicio == default)
            return new ResultadoHorario(false, "La fecha y hora de inicio son obligatorias.", "sin-datos");

        if (inicio <= DateTime.Now)
            return new ResultadoHorario(false, "La cita debe programarse en el futuro.", "pasado");

        if (inicio.Minute % MinutosBloque != 0 || inicio.Second != 0 || inicio.Millisecond != 0)
            return new ResultadoHorario(false, "Los horarios deben iniciar en bloques de 30 minutos.", "fuera");

        var finReal = ObtenerFin(inicio, fin);
        if (finReal <= inicio || finReal - inicio != TimeSpan.FromMinutes(MinutosBloque))
            return new ResultadoHorario(false, "La duración de la cita debe ser de 30 minutos.", "fuera");

        if (inicio.TimeOfDay < Apertura || finReal.TimeOfDay > Cierre || finReal.Date != inicio.Date)
            return new ResultadoHorario(false, "Jornada disponible de 08:00 a 18:00.", "fuera");

        return new ResultadoHorario(true, "Horario disponible · duración estimada 30 min", "ok");
    }

    public static void AsegurarValido(DateTime inicio, DateTime? fin)
    {
        var resultado = Validar(inicio, fin);
        if (!resultado.Valido) throw new ArgumentException(resultado.Mensaje);
    }
}
