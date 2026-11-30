namespace MedicalAppointments.Api.Observabilidad;

/// <summary>
/// Usa el TraceId enviado por el cliente cuando existe; si no, usa el TraceIdentifier de ASP.NET.
/// No activa OpenTelemetry: solo correlaciona los logs estructurados.
/// </summary>
public static class TraceHelper
{
    public const string HeaderName = "X-Trace-Id";

    public static string Obtener(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue(HeaderName, out var valor))
        {
            var traza = valor.ToString();
            if (!string.IsNullOrWhiteSpace(traza)) return traza;
        }

        return context.TraceIdentifier;
    }
}
