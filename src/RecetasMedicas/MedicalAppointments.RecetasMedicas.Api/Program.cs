using System.Text.Json.Serialization;
using MediatR;
using Serilog;
using Serilog.Events;
using MedicalAppointments.RecetasMedicas.Api.Integration;
using MedicalAppointments.RecetasMedicas.Application.Queries.GetRecetaById;
using MedicalAppointments.RecetasMedicas.Domain.Interfaces;
using MedicalAppointments.RecetasMedicas.Persistence.Context;
using MedicalAppointments.RecetasMedicas.Persistence.Extensions;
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
    .Enrich.WithProperty("Api", "Recetas")
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Api} {Message:lj} {Properties:j}{NewLine}{Exception}")
    .WriteTo.File(logFile,
        rollingInterval: RollingInterval.Day,
        shared: true,
        retainedFileCountLimit: 14,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Api} {Message:lj} {Properties:j}{NewLine}{Exception}")
    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
    }
});

builder.Services.AddApiCors(builder.Configuration);
builder.Services.AddApiSecurity(builder.Configuration);

var apiUrls = builder.Configuration.GetSection("ApiUrls");
builder.Services.AddHttpClient<ICitasApiClient, CitasApiClient>(client =>
    client.BaseAddress = new Uri(apiUrls["Citas"] ?? "http://localhost:5000"))
    .AddHttpMessageHandler<ServiceAuthHandler>();

builder.Services.AddHttpClient<IPacientesApiClient, PacientesApiClient>(client =>
    client.BaseAddress = new Uri(apiUrls["Pacientes"] ?? "http://localhost:5015"))
    .AddHttpMessageHandler<ServiceAuthHandler>();

builder.Services.AddHttpClient<INotificacionesApiClient, NotificacionesApiClient>(client =>
    client.BaseAddress = new Uri(apiUrls["Notificaciones"] ?? "http://localhost:5100"))
    .AddHttpMessageHandler<ServiceAuthHandler>();

builder.Services.AddRecetasPersistence(builder.Configuration);
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(GetRecetaByIdQuery).Assembly));

var app = builder.Build();

Log.Information("Servicio {Api} iniciado. LogFile {LogFile}", "Recetas", logFile);

await app.Services.InitializeConfiguredDatabaseAsync<RecetasDbContext>();

app.UseSerilogRequestLogging();
app.UseCors(SecurityExtensions.CorsPolicy);
app.UseApiSecurity();
app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();

try
{
    app.Run();
}
finally
{
    Log.CloseAndFlush();
}
