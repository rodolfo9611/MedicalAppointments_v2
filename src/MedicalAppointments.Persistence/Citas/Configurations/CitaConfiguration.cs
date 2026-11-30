using MedicalAppointments.Domain.Citas.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nuget.Persistence;

namespace MedicalAppointments.Persistence.Citas.Configurations;

public class CitaConfiguration : IEntityTypeConfiguration<Cita>
{
    public void Configure(EntityTypeBuilder<Cita> builder)
    {
        builder.ToTable("Citas", DatabaseSchemas.Citas);

        builder.HasKey(c => c.CitaID);
        builder.Property(c => c.CitaID).ValueGeneratedOnAdd();

        builder.Property(c => c.PacienteID).IsRequired();
        builder.Property(c => c.MedicoID).IsRequired();
        builder.Property(c => c.EstadoCitaID).IsRequired();
        builder.Property(c => c.FechaHoraInicio).IsRequired();
        builder.Property(c => c.FechaCreacion).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.Property(c => c.Motivo).HasMaxLength(1000);
        builder.Property(c => c.Observaciones).HasMaxLength(2000);
        builder.Property(c => c.NombreMedico).HasMaxLength(150);
        builder.Property(c => c.Especialidad).HasMaxLength(150);

        builder.Property(c => c.PacienteLlegado).IsRequired().HasDefaultValue(false);
        builder.Property(c => c.FechaLlegada);
        builder.Property(c => c.EnConsulta).IsRequired().HasDefaultValue(false);
        builder.Property(c => c.FechaInicioConsulta);
        builder.Property(c => c.PacienteAusente).IsRequired().HasDefaultValue(false);

        builder.HasOne<EstadoCita>()
            .WithMany()
            .HasForeignKey(c => c.EstadoCitaID)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(c => c.UsuarioCreacionID)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => new { c.MedicoID, c.FechaHoraInicio, c.FechaHoraFin })
            .HasFilter("[EstadoCitaID] <> 5")
            .HasDatabaseName("IX_Citas_Medico_Fecha_Activas");

        builder.HasIndex(c => c.PacienteID)
            .HasDatabaseName("IX_Citas_PacienteID");

        builder.HasIndex(c => c.EstadoCitaID)
            .HasDatabaseName("IX_Citas_EstadoCitaID");
    }
}
