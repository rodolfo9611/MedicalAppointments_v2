using MedicalAppointments.Domain.Citas.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nuget.Persistence;

namespace MedicalAppointments.Persistence.Citas.Configurations;

public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuarios", DatabaseSchemas.Seguridad);

        builder.HasKey(u => u.UsuarioID);
        builder.Property(u => u.UsuarioID).ValueGeneratedOnAdd();

        builder.Property(u => u.NombreUsuario).IsRequired().HasMaxLength(100);
        builder.Property(u => u.Nombre).IsRequired().HasMaxLength(200);
        builder.Property(u => u.Rol).IsRequired().HasMaxLength(30);
        builder.Property(u => u.MedicoID);
        builder.Property(u => u.Activo).IsRequired().HasDefaultValue(true);
        builder.Property(u => u.Salt).IsRequired().HasMaxLength(100);
        builder.Property(u => u.ContrasenaHash).IsRequired().HasMaxLength(200);

        builder.HasOne<Rol>()
            .WithMany()
            .HasForeignKey(u => u.Rol)
            .HasPrincipalKey(r => r.Codigo)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(u => u.NombreUsuario)
            .IsUnique()
            .HasDatabaseName("IX_Usuarios_NombreUsuario");
    }
}
