using System.Text.Json.Serialization;
using MediatR;
using MedicalAppointments.Api.Observabilidad;
using MedicalAppointments.Api.Swagger;
using Serilog;
using Serilog.Events;
using MedicalAppointments.Core.Citas.Queries.GetCitaById;
using MedicalAppointments.Domain.Citas.Entities;
using MedicalAppointments.Domain.Citas.Interfaces;
using MedicalAppointments.Infrastructure.Integration;
using MedicalAppointments.Persistence.Citas.Context;
using MedicalAppointments.Persistence.Extensions;
using Microsoft.EntityFrameworkCore;
using Nuget.Persistence.Extensions;
using Nuget.Security;

var builder = WebApplication.CreateBuilder(args);

var logDir = Environment.GetEnvironmentVariable("MEDICORE_LOG_DIR")
             ?? Path.Combine(AppContext.BaseDirectory, "logs");
Directory.CreateDirectory(logDir);
var logFile = Path.Combine(logDir, "clinica-.txt");

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Api", "Citas-Auth")
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Api} {Message:lj} {Properties:j}{NewLine}{Exception}")
    .WriteTo.File(logFile,
        rollingInterval: RollingInterval.Day,
        shared: true,
        retainedFileCountLimit: 14,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Api} {Message:lj} {Properties:j}{NewLine}{Exception}")
    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    c.IncludeXmlComments(xmlPath);
    c.UseInlineDefinitionsForEnums();
    c.SchemaFilter<EnumDescriptionSchemaFilter>();
});

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddApiCors(builder.Configuration);
builder.Services.AddApiSecurity(builder.Configuration);
builder.Services.AddSingleton<IncidenteObservabilidadStore>();

builder.Services.AddHttpClient("PacientesClient")
    .AddHttpMessageHandler<ServiceAuthHandler>();
builder.Services.AddScoped<IHistorialClinicoClient, HistorialClinicoClient>();

builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(GetCitaByIdQuery).Assembly));

var app = builder.Build();

app.Services.GetRequiredService<IncidenteObservabilidadStore>().Seed();
Log.Information("Servicio {Api} iniciado. LogFile {LogFile}", "Citas-Auth", logFile);

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<CitasDbContext>();
    await dbContext.EnsureModelTablesAsync();
    await dbContext.MigrarCatalogoEstadosOficialesAsync();

    // Catálogo de perfiles: Admin, Doctor (código Medico), Recepción y Servicio.
    var rolesDemo = new[]
    {
        (Roles.Admin, "Administración"),
        (Roles.Medico, "Doctor"),
        (Roles.Recepcionista, "Recepcionista"),
        (Roles.Servicio, "Llamada entre servicios")
    };

    foreach (var (codigo, nombre) in rolesDemo)
    {
        var rol = await dbContext.Roles.FindAsync(codigo);
        if (rol is null)
        {
            dbContext.Roles.Add(new Rol { Codigo = codigo, Nombre = nombre });
        }
        else
        {
            rol.Nombre = nombre;
        }
    }

    await dbContext.SaveChangesAsync();

    // La configuración solo siembra la tabla; en ejecución el login consulta SQL.
    var usuariosDemo = builder.Configuration.GetSection("DemoUsers").Get<List<DemoUserConfig>>()
        ?? new List<DemoUserConfig>();

    var rolesValidos = new[] { Roles.Admin, Roles.Medico, Roles.Recepcionista, Roles.Servicio };

    foreach (var demo in usuariosDemo)
    {
        var nombreUsuario = demo.Usuario.Trim().ToLowerInvariant();
        var existente = await dbContext.Usuarios
            .FirstOrDefaultAsync(u => u.NombreUsuario == nombreUsuario);

        if (existente is null)
        {
            existente = new Usuario { NombreUsuario = nombreUsuario };
            dbContext.Usuarios.Add(existente);
        }

        existente.Nombre = demo.Nombre;
        existente.Rol = demo.Rol;
        existente.MedicoID = demo.MedicoID;
        existente.Activo = demo.Activo;
        existente.Salt = demo.Salt;
        existente.ContrasenaHash = demo.Hash;

        await dbContext.SaveChangesAsync();

        var deseados = (demo.Roles is { Length: > 0 } ? demo.Roles : new[] { demo.Rol })
            .Where(r => rolesValidos.Contains(r, StringComparer.OrdinalIgnoreCase))
            .Select(r => rolesValidos.First(v => string.Equals(v, r, StringComparison.OrdinalIgnoreCase)))
            .Distinct()
            .ToArray();

        var asignados = await dbContext.UsuarioRoles
            .Where(ur => ur.UsuarioID == existente.UsuarioID)
            .ToListAsync();

        foreach (var asignado in asignados.Where(a => !deseados.Contains(a.RolCodigo)))
            dbContext.UsuarioRoles.Remove(asignado);

        foreach (var codigo in deseados.Where(d => !asignados.Any(a => a.RolCodigo == d)))
            dbContext.UsuarioRoles.Add(new UsuarioRol
            {
                UsuarioID = existente.UsuarioID,
                RolCodigo = codigo
            });

        await dbContext.SaveChangesAsync();
    }
}

app.UseSerilogRequestLogging();
app.UseCors(SecurityExtensions.CorsPolicy);
app.UseApiSecurity();
app.MapControllers();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

try
{
    app.Run();
}
finally
{
    Log.CloseAndFlush();
}
