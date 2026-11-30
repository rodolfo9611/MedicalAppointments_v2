using MedicalAppointments.Domain.Citas.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nuget.Persistence;

namespace MedicalAppointments.Persistence.Citas.Configurations;

public class RolConfiguration : IEntityTypeConfiguration<Rol>
{
    public void Configure(EntityTypeBuilder<Rol> builder)
    {
        builder.ToTable("Roles", DatabaseSchemas.Seguridad);
        builder.HasKey(r => r.Codigo);
        builder.Property(r => r.Codigo).HasMaxLength(30).IsRequired();
        builder.Property(r => r.Nombre).HasMaxLength(100).IsRequired();

        builder.HasData(
            new Rol { Codigo = "Admin", Nombre = "Administración" },
            new Rol { Codigo = "Medico", Nombre = "Doctor" },
            new Rol { Codigo = "Recepcionista", Nombre = "Recepcionista" },
            new Rol { Codigo = "Servicio", Nombre = "Llamada entre servicios" });
    }
}
