using MedicalAppointments.Domain.Citas.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nuget.Persistence;

namespace MedicalAppointments.Persistence.Citas.Configurations;

public class EstadoCitaConfiguration : IEntityTypeConfiguration<EstadoCita>
{
    public void Configure(EntityTypeBuilder<EstadoCita> builder)
    {
        builder.ToTable("EstadosCita", DatabaseSchemas.Catalogos);

        builder.HasKey(e => e.EstadoCitaID);
        builder.Property(e => e.EstadoCitaID).ValueGeneratedOnAdd();
        builder.Property(e => e.Orden).HasDefaultValue(0);
        builder.Property(e => e.Activo).HasDefaultValue(true);

        builder.Property(e => e.Codigo).HasMaxLength(30).IsRequired();
        builder.Property(e => e.Nombre).HasMaxLength(100).IsRequired();

        builder.HasIndex(e => e.Codigo)
            .IsUnique()
            .HasDatabaseName("IX_EstadosCita_Codigo");

        builder.HasData(
            new EstadoCita { EstadoCitaID = 1, Codigo = "AGENDADA", Nombre = "Agendada", Orden = 1, Activo = true },
            new EstadoCita { EstadoCitaID = 2, Codigo = "CITADA", Nombre = "Citada", Orden = 2, Activo = true },
            new EstadoCita { EstadoCitaID = 3, Codigo = "PENDIENTE_RESULTADOS", Nombre = "Pendiente de Resultados", Orden = 3, Activo = true },
            new EstadoCita { EstadoCitaID = 4, Codigo = "CONCLUIDA", Nombre = "Concluida", Orden = 4, Activo = true },
            new EstadoCita { EstadoCitaID = 5, Codigo = "CANCELADA", Nombre = "Cancelada", Orden = 5, Activo = true });
    }
}
