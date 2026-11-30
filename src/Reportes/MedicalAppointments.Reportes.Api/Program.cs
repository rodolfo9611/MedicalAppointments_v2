using System.Reflection;
using System.Text.Json.Serialization;
using MediatR;
using Serilog;
using Serilog.Events;
using MedicalAppointments.Reportes.Application.Queries.Dashboard;
using MedicalAppointments.Reportes.Domain.Common;
using MedicalAppointments.Reportes.Infrastructure.Extensions;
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
    .Enrich.WithProperty("Api", "Reportes")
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
builder.Services.AddSwaggerGen(options =>
{
    var assemblies = new[]
    {
        typeof(GetDashboardQuery).Assembly,
        typeof(ApiUrlsOptions).Assembly,
        typeof(ReportesHttpClientExtensions).Assembly,
        Assembly.GetExecutingAssembly()
    };

    foreach (var assembly in assemblies.Distinct())
    {
        var xmlFile = $"{assembly.GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);

        if (File.Exists(xmlPath))
        {
            options.IncludeXmlComments(xmlPath);
        }
    }
});

builder.Services.AddApiCors(builder.Configuration);
builder.Services.AddApiSecurity(builder.Configuration);

var apiUrls = builder.Configuration.GetSection(ApiUrlsOptions.SectionName).Get<ApiUrlsOptions>() ?? new ApiUrlsOptions();
builder.Services.AddReportesApiClients(apiUrls);

builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(GetDashboardQuery).Assembly));

var app = builder.Build();

Log.Information("Servicio {Api} iniciado. LogFile {LogFile}", "Reportes", logFile);

app.UseSerilogRequestLogging();
app.UseCors(SecurityExtensions.CorsPolicy);
app.UseApiSecurity();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

try
{
    app.Run();
}
finally
{
    Log.CloseAndFlush();
}
