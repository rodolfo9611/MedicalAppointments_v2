using MedicalAppointments.Domain.Citas.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nuget.Persistence;

namespace MedicalAppointments.Persistence.Citas.Configurations;

public class UsuarioRolConfiguration : IEntityTypeConfiguration<UsuarioRol>
{
    public void Configure(EntityTypeBuilder<UsuarioRol> builder)
    {
        builder.ToTable("UsuarioRoles", DatabaseSchemas.Seguridad);
        builder.HasKey(ur => new { ur.UsuarioID, ur.RolCodigo });

        builder.Property(ur => ur.UsuarioID).IsRequired();
        builder.Property(ur => ur.RolCodigo).IsRequired().HasMaxLength(30);

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(ur => ur.UsuarioID)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Rol>()
            .WithMany()
            .HasForeignKey(ur => ur.RolCodigo)
            .HasPrincipalKey(r => r.Codigo)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(ur => ur.RolCodigo)
            .HasDatabaseName("IX_UsuarioRoles_RolCodigo");
    }
}
