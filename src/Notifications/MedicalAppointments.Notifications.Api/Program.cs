using System.Reflection;
using System.Text.Json.Serialization;
using MediatR;
using Serilog;
using Serilog.Events;
using MedicalAppointments.Notifications.Api.Swagger;
using MedicalAppointments.Notifications.Application.Integration;
using MedicalAppointments.Notifications.Application.Queries.GetNotificacionesPaged;
using MedicalAppointments.Notifications.Persistence.Context;
using MedicalAppointments.Notifications.Persistence.Extensions;
using MedicalAppointments.Notifications.Worker;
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
    .Enrich.WithProperty("Api", "Notificaciones")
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
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        c.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);

    c.SchemaFilter<EnumStringSchemaFilter>();
});

builder.Services.AddApiCors(builder.Configuration);
builder.Services.AddApiSecurity(builder.Configuration);

builder.Services.AddHttpClient("CitasClient")
    .AddHttpMessageHandler<ServiceAuthHandler>();
builder.Services.AddHttpClient("PacientesClient")
    .AddHttpMessageHandler<ServiceAuthHandler>();
builder.Services.AddNotificationPersistence(builder.Configuration);

builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(GetNotificacionesPagedQuery).Assembly));

builder.Services.AddSingleton<INotificacionHistorialReporter, NotificacionHistorialReporter>();

// Registra el Worker Service en segundo plano
builder.Services.AddHostedService<NotificationWorker>();

var app = builder.Build();

Log.Information("Servicio {Api} iniciado. LogFile {LogFile}", "Notificaciones", logFile);

await app.Services.InitializeConfiguredDatabaseAsync<NotificationsDbContext>();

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
