using MedicalAppointments.Notifications.Application.Integration;
using MedicalAppointments.Notifications.Persistence.Extensions;
using MedicalAppointments.Notifications.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Nuget.Security;
using Serilog;
using Serilog.Events;

var builder = Host.CreateApplicationBuilder(args);

var logDir = Environment.GetEnvironmentVariable("MEDICORE_LOG_DIR")
             ?? Path.Combine(AppContext.BaseDirectory, "logs");
Directory.CreateDirectory(logDir);
var logFile = Path.Combine(logDir, "clinica-.txt");

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithProperty("Api", "Notificaciones-Worker")
    .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Api} {Message:lj} {Properties:j}{NewLine}{Exception}")
    .WriteTo.File(logFile,
        rollingInterval: RollingInterval.Day,
        shared: true,
        retainedFileCountLimit: 14,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Api} {Message:lj} {Properties:j}{NewLine}{Exception}")
    .CreateLogger();

builder.Logging.AddSerilog(Log.Logger, dispose: false);

builder.Services.AddApiSecurity(builder.Configuration);
builder.Services.AddHttpClient("CitasClient")
    .AddHttpMessageHandler<ServiceAuthHandler>();
builder.Services.AddHttpClient("PacientesClient")
    .AddHttpMessageHandler<ServiceAuthHandler>();
builder.Services.AddNotificationPersistence(builder.Configuration);
builder.Services.AddSingleton<INotificacionHistorialReporter, NotificacionHistorialReporter>();
builder.Services.AddHostedService<NotificationWorker>();

var host = builder.Build();

Log.Information("Servicio {Api} iniciado. LogFile {LogFile}", "Notificaciones-Worker", logFile);

try
{
    host.Run();
}
finally
{
    Log.CloseAndFlush();
}
