using Microsoft.EntityFrameworkCore;
using MicroservicioPacientes.Domain;
using Nuget.Persistence;

namespace MicroservicioPacientes.Infrastructure;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Paciente> Pacientes => Set<Paciente>();
    public DbSet<HistorialMedico> HistorialesMedicos => Set<HistorialMedico>();
    public DbSet<TipoEventoCatalogo> TiposEvento => Set<TipoEventoCatalogo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema(DatabaseSchemas.Pacientes);

        modelBuilder.Entity<Paciente>(entity =>
        {
            entity.ToTable("Pacientes", DatabaseSchemas.Pacientes);
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Id).HasColumnName("PacienteID").ValueGeneratedOnAdd();

            entity.Property(p => p.Nombre).IsRequired().HasMaxLength(100);
            entity.Property(p => p.Apellido).IsRequired().HasMaxLength(100);
            entity.Property(p => p.DocumentoIdentidad).IsRequired().HasMaxLength(30);
            entity.Property(p => p.FechaNacimiento).HasDefaultValueSql("SYSUTCDATETIME()");
            entity.Property(p => p.CodigoPaciente).IsRequired().HasMaxLength(30);
            entity.Property(p => p.CorreoElectronico).HasMaxLength(150);
            entity.Property(p => p.Telefono).HasMaxLength(30);

            entity.HasIndex(p => p.CodigoPaciente)
                .IsUnique()
                .HasDatabaseName("IX_Pacientes_CodigoPaciente");

            entity.HasIndex(p => p.DocumentoIdentidad)
                .IsUnique()
                .HasDatabaseName("IX_Pacientes_DocumentoIdentidad");
        });

        modelBuilder.Entity<TipoEventoCatalogo>(entity =>
        {
            entity.ToTable("TiposEvento", DatabaseSchemas.Pacientes);
            entity.HasKey(t => t.Codigo);
            entity.Property(t => t.Codigo).HasMaxLength(100).IsRequired();
            entity.Property(t => t.Nombre).HasMaxLength(200).IsRequired();

            entity.HasData(
                new TipoEventoCatalogo { Codigo = "ConsultaGeneral", Nombre = "Consulta general" },
                new TipoEventoCatalogo { Codigo = "Control", Nombre = "Control" },
                new TipoEventoCatalogo { Codigo = "CitaCreada", Nombre = "Cita creada" },
                new TipoEventoCatalogo { Codigo = "AtencionRegistrada", Nombre = "Atención registrada" },
                new TipoEventoCatalogo { Codigo = "CambioEstado", Nombre = "Cambio de estado" },
                new TipoEventoCatalogo { Codigo = "Reprogramacion", Nombre = "Reprogramación" },
                new TipoEventoCatalogo { Codigo = "NotificacionEnviada", Nombre = "Notificación enviada" },
                new TipoEventoCatalogo { Codigo = "RecetaEmitida", Nombre = "Receta emitida" },
                new TipoEventoCatalogo { Codigo = "RecetaAnulada", Nombre = "Receta anulada" });
        });

        modelBuilder.Entity<HistorialMedico>(entity =>
        {
            entity.ToTable("HistorialesMedicos", DatabaseSchemas.Pacientes);
            entity.HasKey(h => h.Id);
            entity.Property(h => h.Id).HasColumnName("HistorialID").ValueGeneratedOnAdd();
            entity.Property(h => h.PacienteId).HasColumnName("PacienteID").IsRequired();

            entity.Property(h => h.TipoEvento).IsRequired().HasMaxLength(100);
            entity.Property(h => h.Descripcion).IsRequired().HasMaxLength(2000);
            entity.Property(h => h.Diagnostico).IsRequired().HasMaxLength(2000);
            entity.Property(h => h.Tratamiento).IsRequired().HasMaxLength(2000);
            entity.Property(h => h.EventKey).IsRequired().HasMaxLength(200);
            entity.Property(h => h.MotivoReprogramacion).HasMaxLength(500);
            entity.Property(h => h.FechaRegistro).HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasOne<Paciente>()
                .WithMany(p => p.Historiales)
                .HasForeignKey(h => h.PacienteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<TipoEventoCatalogo>()
                .WithMany()
                .HasForeignKey(h => h.TipoEvento)
                .HasPrincipalKey(t => t.Codigo)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(h => h.EventKey)
                .IsUnique()
                .HasDatabaseName("IX_HistorialesMedicos_EventKey");

            entity.HasIndex(h => new { h.CitaID, h.TipoEvento })
                .HasDatabaseName("IX_HistorialesMedicos_CitaID_TipoEvento");
        });
    }
}
