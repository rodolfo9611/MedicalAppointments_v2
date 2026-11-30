using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Nuget.Security;

/// <summary>Registro centralizado de autenticación, autorización y CORS para las 5 APIs.</summary>
public static class SecurityExtensions
{
    public const string CorsPolicy = "ApiCors";

    public static IServiceCollection AddApiSecurity(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var settings = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>() ?? new JwtSettings();
        if (string.IsNullOrWhiteSpace(settings.Key) || settings.KeyBytes.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:Key debe tener al menos 32 bytes. Revise la configuración.");
        }

        settings.Issuer = string.IsNullOrWhiteSpace(settings.Issuer) ? "MediCareHub" : settings.Issuer;
        settings.Audience = string.IsNullOrWhiteSpace(settings.Audience) ? "MediCareHub.Client" : settings.Audience;
        if (settings.ExpiryMinutes <= 0) settings.ExpiryMinutes = 480;

        services.AddSingleton(settings);
        services.AddSingleton<JwtTokenService>();
        services.AddHttpContextAccessor();
        services.AddTransient<ServiceAuthHandler>();

        services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = settings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = settings.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(settings.KeyBytes),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1)
                };

                // Las descargas se abren con window.open, que no permite enviar headers.
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var token = context.Request.Query["access_token"];
                        if (!string.IsNullOrEmpty(token)) context.Token = token;
                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(Policies.Admin, policy =>
                policy.RequireAuthenticatedUser().RequireRole(Roles.Admin, Roles.Servicio));

            // Admin es superusuario: conserva Dashboard/Reportes y además opera
            // la agenda, el historial clínico y las recetas como doctor y recepción.
            options.AddPolicy(Policies.Medico, policy =>
                policy.RequireAuthenticatedUser().RequireRole(
                    Roles.Admin, Roles.Medico, Roles.Servicio));

            options.AddPolicy(Policies.Recepcionista, policy =>
                policy.RequireAuthenticatedUser().RequireRole(
                    Roles.Admin, Roles.Recepcionista, Roles.Servicio));

            options.AddPolicy(Policies.ImpresionRecetas, policy =>
                policy.RequireAuthenticatedUser().RequireRole(
                    Roles.Admin,
                    Roles.Medico,
                    Roles.Recepcionista,
                    Roles.Servicio));

            options.AddPolicy(Policies.GestionCitas, policy =>
                policy.RequireAuthenticatedUser().RequireRole(
                    Roles.Admin,
                    Roles.Medico,
                    Roles.Recepcionista,
                    Roles.Servicio));

            options.AddPolicy(Policies.Clinico, policy =>
                policy.RequireAuthenticatedUser().RequireRole(
                    Roles.Admin,
                    Roles.Medico,
                    Roles.Recepcionista,
                    Roles.Servicio));

            options.AddPolicy(Policies.Cualquiera, policy =>
                policy.RequireAuthenticatedUser().RequireRole(
                    Roles.Admin,
                    Roles.Medico,
                    Roles.Recepcionista,
                    Roles.Servicio));
        });

        return services;
    }

    public static IServiceCollection AddApiCors(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var origenes = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? new[] { "http://localhost:4200" };

        services.AddCors(options =>
        {
            options.AddPolicy(CorsPolicy, policy =>
                policy.WithOrigins(origenes)
                      .AllowAnyHeader()
                      .AllowAnyMethod());
        });

        return services;
    }

    public static WebApplication UseApiSecurity(this WebApplication app)
    {
        app.UseAuthentication();
        app.UseAuthorization();
        return app;
    }
}
