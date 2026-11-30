using System.Net.Http.Headers;
using Microsoft.AspNetCore.Http;

namespace Nuget.Security;

/// <summary>
/// Las llamadas entre microservicios usan siempre un JWT de servicio. Reenviar el
/// token del usuario permitiría que una petición interna herede —y evada— las
/// políticas RBAC del servicio destino. La identidad del médico se transmite
/// explícitamente en el comando cuando la operación lo requiere.
/// </summary>
public sealed class ServiceAuthHandler : DelegatingHandler
{
    private readonly JwtTokenService _tokens;

    public ServiceAuthHandler(JwtTokenService tokens) => _tokens = tokens;

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", _tokens.CrearTokenServicio());
        return base.SendAsync(request, cancellationToken);
    }
}
