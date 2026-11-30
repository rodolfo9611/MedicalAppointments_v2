using System.Data;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Nuget.Persistence.Extensions;

/// <summary>
/// Registra un DbContext seleccionando el proveedor de persistencia exclusivamente
/// mediante configuración, sin modificar la lógica de negocio de los microservicios.
/// </summary>
public static class PersistenceProviderExtensions
{
    /// <summary>
    /// Agrega un DbContext usando Persistence:Provider = InMemory | SqlServer.
    /// </summary>
    public static IServiceCollection AddConfiguredDbContext<TContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        string connectionStringName = "DefaultConnection",
        string? inMemoryDatabaseName = null)
        where TContext : DbContext
    {
        var provider = configuration["Persistence:Provider"] ?? "SqlServer";
        var databaseName = configuration["Persistence:InMemoryDatabaseName"]
                           ?? inMemoryDatabaseName
                           ?? typeof(TContext).Name;

        if (string.Equals(provider, "InMemory", StringComparison.OrdinalIgnoreCase))
        {
            services.AddDbContext<TContext>(options => options.UseInMemoryDatabase(databaseName));
            return services;
        }

        var connectionString = configuration.GetConnectionString(connectionStringName)
                               ?? configuration.GetConnectionString("CitasDB")
                               ?? configuration.GetConnectionString("NotificationsDB");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"No se encontró la cadena de conexión '{connectionStringName}' para el proveedor SqlServer.");
        }

        services.AddDbContext<TContext>(options => options.UseSqlServer(connectionString));
        return services;
    }

    /// <summary>
    /// Inicializa únicamente el esquema del que es dueño este contexto.
    /// </summary>
    public static async Task InitializeConfiguredDatabaseAsync<TContext>(
        this IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
        where TContext : DbContext
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<TContext>();
        await context.EnsureModelTablesAsync(cancellationToken);
    }

    /// <summary>
    /// Crea los esquemas y las tablas que faltan del modelo. Cada microservicio
    /// ejecuta este método sobre su propio esquema, por lo que no hay dos dueños
    /// modificando las mismas tablas.
    /// </summary>
    public static async Task EnsureModelTablesAsync(
        this DbContext context,
        CancellationToken cancellationToken = default)
    {
        await context.Database.EnsureCreatedAsync(cancellationToken);

        if (!context.Database.IsRelational())
            return;

        var esquemas = context.Model.GetEntityTypes()
            .Select(ObtenerEsquema)
            .Where(schema => !string.IsNullOrWhiteSpace(schema))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        await AsegurarSchemasAsync(context, esquemas!, cancellationToken);

        var tablasModelo = context.Model.GetEntityTypes()
            .Select(ObtenerNombreCompleto)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (tablasModelo.Length == 0)
            return;

        var existentes = await ObtenerTablasExistentesAsync(context, esquemas!, cancellationToken);
        if (tablasModelo.All(existentes.Contains))
            return;

        var faltan = tablasModelo.Where(table => !existentes.Contains(table))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (existentes.Count == 0)
        {
            var creator = context.GetService<IRelationalDatabaseCreator>();
            await creator.CreateTablesAsync(cancellationToken);
            return;
        }

        // La BD ya existe y solo faltan tablas de este esquema. Generamos el SQL
        // desde el propio modelo de EF para no tocar las tablas de otros servicios.
        var differ = context.GetService<IMigrationsModelDiffer>();
        var generador = context.GetService<IMigrationsSqlGenerator>();
        var modeloDiseno = context.GetService<IDesignTimeModel>().Model;
        var modeloRelacional = modeloDiseno.GetRelationalModel();
        var operaciones = differ.GetDifferences(null, modeloRelacional)
            .Where(o => EsOperacionDeTablas(o, faltan))
            .ToList();

        if (operaciones.Count == 0)
        {
            throw new InvalidOperationException(
                $"No se pudo generar el SQL de las tablas faltantes de {context.GetType().Name}: " +
                $"{string.Join(", ", faltan)}.");
        }

        foreach (var comando in generador.Generate(operaciones, modeloDiseno))
        {
            await context.Database.ExecuteSqlRawAsync(comando.CommandText, cancellationToken);
        }
    }

    private static string? ObtenerEsquema(IEntityType entity)
        => entity.GetSchema() ?? entity.Model.GetDefaultSchema();

    private static string ObtenerNombreCompleto(IEntityType entity)
    {
        var esquema = ObtenerEsquema(entity) ?? "dbo";
        return $"{esquema}.{entity.GetTableName()}";
    }

    private static async Task AsegurarSchemasAsync(
        DbContext context,
        IReadOnlyCollection<string> esquemas,
        CancellationToken cancellationToken)
    {
        if (esquemas.Count == 0)
            return;

        foreach (var esquema in esquemas)
        {
            if (!Regex.IsMatch(esquema, "^[A-Za-z_][A-Za-z0-9_]*$"))
            {
                throw new InvalidOperationException($"Nombre de esquema no válido: '{esquema}'.");
            }

            await context.Database.ExecuteSqlRawAsync(
                $"IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'{esquema}') " +
                $"EXEC sp_executesql N'CREATE SCHEMA [{esquema}]'",
                cancellationToken);
        }
    }

    private static bool EsOperacionDeTablas(MigrationOperation operacion, HashSet<string> tablas)
    {
        var nombre = operacion switch
        {
            CreateTableOperation o => Nombre(o.Schema, o.Name),
            CreateIndexOperation o => Nombre(o.Schema, o.Table),
            AddForeignKeyOperation o => Nombre(o.Schema, o.Table),
            AddPrimaryKeyOperation o => Nombre(o.Schema, o.Table),
            AddUniqueConstraintOperation o => Nombre(o.Schema, o.Table),
            InsertDataOperation o => Nombre(o.Schema, o.Table),
            _ => null
        };

        return nombre is not null && tablas.Contains(nombre);
    }

    private static string Nombre(string? esquema, string tabla)
        => $"{esquema ?? "dbo"}.{tabla}";

    private static async Task<HashSet<string>> ObtenerTablasExistentesAsync(
        DbContext context,
        IReadOnlyCollection<string> esquemas,
        CancellationToken cancellationToken)
    {
        var resultado = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (esquemas.Count == 0)
            return resultado;

        var conexion = context.Database.GetDbConnection();
        await using var comando = conexion.CreateCommand();

        var parametros = esquemas.Select((esquema, indice) => ($"@esquema{indice}", esquema)).ToArray();
        comando.CommandText = $"""
            SELECT TABLE_SCHEMA, TABLE_NAME
            FROM INFORMATION_SCHEMA.TABLES
            WHERE TABLE_TYPE = 'BASE TABLE'
              AND TABLE_SCHEMA IN ({string.Join(", ", parametros.Select(p => p.Item1))})
            """;

        foreach (var (nombre, valor) in parametros)
        {
            var parametro = comando.CreateParameter();
            parametro.ParameterName = nombre;
            parametro.Value = valor;
            comando.Parameters.Add(parametro);
        }

        var abrirConexion = conexion.State != ConnectionState.Open;
        if (abrirConexion)
            await conexion.OpenAsync(cancellationToken);

        try
        {
            await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
            while (await lector.ReadAsync(cancellationToken))
            {
                resultado.Add(Nombre(lector.GetString(0), lector.GetString(1)));
            }
        }
        finally
        {
            if (abrirConexion)
                await conexion.CloseAsync();
        }

        return resultado;
    }
}
