using System.Text;
using MedicalAppointments.Persistence.Citas.Context;
using MedicalAppointments.Notifications.Persistence.Context;
using MedicalAppointments.RecetasMedicas.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using MicroservicioPacientes.Infrastructure;

// Genera el DDL completo del diseño coherente directamente desde los modelos EF.
// No necesita una conexión real: solo usa el proveedor SQL Server para generar SQL.
const string sqlServer = "Server=(local);Database=CitasDB;Integrated Security=true;TrustServerCertificate=true;";

var salida = args.Length > 0 ? args[0] : "database/EsquemaCoherente.sql";
var contextoRaiz = Path.GetDirectoryName(Path.GetFullPath(salida))!;
Directory.CreateDirectory(contextoRaiz);

var contextos = new (string Nombre, Func<DbContext> Crear)[]
{
    ("seguridad + catalogos + citas", () => new CitasDbContext(
        new DbContextOptionsBuilder<CitasDbContext>().UseSqlServer(sqlServer).Options)),
    ("pacientes", () => new ApplicationDbContext(
        new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(sqlServer).Options)),
    ("notificaciones", () => new NotificationsDbContext(
        new DbContextOptionsBuilder<NotificationsDbContext>().UseSqlServer(sqlServer).Options)),
    ("recetas", () => new RecetasDbContext(
        new DbContextOptionsBuilder<RecetasDbContext>().UseSqlServer(sqlServer).Options))
};

var sql = new StringBuilder();
sql.AppendLine("-- Esquema coherente de CitasDB generado desde los modelos EF Core 9.");
sql.AppendLine("-- No ejecutar sobre una BD con el esquema antiguo: recrear CitasDB primero.");
sql.AppendLine();

foreach (var (nombre, crear) in contextos)
{
    using var contexto = crear();

    // Acceder al modelo fuerza la validación de relaciones, índices y defaults.
    var entidades = contexto.Model.GetEntityTypes().Count();
    Console.Error.WriteLine($"Modelo validado: {nombre} ({entidades} entidades)");

    sql.AppendLine($"-- ==================== {nombre} ====================");
    sql.AppendLine(contexto.Database.GenerateCreateScript());
    sql.AppendLine();
}

// Integridad referencial del diseño unificado. Estas FK viven en la base de datos
// y se pueden eliminar en bloque si en el futuro se separan los servicios.
var integridad = new[]
{
    "ALTER TABLE [clinica].[Citas] ADD CONSTRAINT [FK_Citas_Pacientes_PacienteID] FOREIGN KEY ([PacienteID]) REFERENCES [clinica].[Pacientes] ([PacienteID]) ON DELETE NO ACTION ON UPDATE NO ACTION;",
    "ALTER TABLE [clinica].[RecetasMedicas] ADD CONSTRAINT [FK_RecetasMedicas_Citas_CitaID] FOREIGN KEY ([CitaID]) REFERENCES [clinica].[Citas] ([CitaID]) ON DELETE NO ACTION ON UPDATE NO ACTION;",
    "ALTER TABLE [clinica].[RecetasMedicas] ADD CONSTRAINT [FK_RecetasMedicas_Pacientes_PacienteID] FOREIGN KEY ([PacienteID]) REFERENCES [clinica].[Pacientes] ([PacienteID]) ON DELETE NO ACTION ON UPDATE NO ACTION;",
    "ALTER TABLE [clinica].[Notificaciones] ADD CONSTRAINT [FK_Notificaciones_Citas_CitaID] FOREIGN KEY ([CitaID]) REFERENCES [clinica].[Citas] ([CitaID]) ON DELETE NO ACTION ON UPDATE NO ACTION;",
    "ALTER TABLE [clinica].[Notificaciones] ADD CONSTRAINT [FK_Notificaciones_Pacientes_PacienteID] FOREIGN KEY ([PacienteID]) REFERENCES [clinica].[Pacientes] ([PacienteID]) ON DELETE NO ACTION ON UPDATE NO ACTION;",
    "ALTER TABLE [clinica].[Notificaciones] ADD CONSTRAINT [FK_Notificaciones_RecetasMedicas_RecetaMedicaID] FOREIGN KEY ([RecetaMedicaID]) REFERENCES [clinica].[RecetasMedicas] ([RecetaMedicaID]) ON DELETE NO ACTION ON UPDATE NO ACTION;",
    "ALTER TABLE [clinica].[Notificaciones] ADD CONSTRAINT [FK_Notificaciones_TiposNotificacion_TipoNotificacion] FOREIGN KEY ([TipoNotificacion]) REFERENCES [clinica].[TiposNotificacion] ([Codigo]) ON DELETE NO ACTION ON UPDATE NO ACTION;",
    "CREATE INDEX [IX_RecetasMedicas_CitaID] ON [clinica].[RecetasMedicas] ([CitaID]);",
    "CREATE INDEX [IX_Notificaciones_PacienteID] ON [clinica].[Notificaciones] ([PacienteID]);",
    "CREATE INDEX [IX_Notificaciones_RecetaMedicaID] ON [clinica].[Notificaciones] ([RecetaMedicaID]);"
};

sql.AppendLine("-- ==================== integridad referencial unificada ====================");
foreach (var instruccion in integridad)
    sql.AppendLine(instruccion);
sql.AppendLine();

File.WriteAllText(salida, sql.ToString(), Encoding.UTF8);
Console.WriteLine($"Script generado: {Path.GetFullPath(salida)}");
