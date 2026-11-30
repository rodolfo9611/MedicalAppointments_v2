using MedicalAppointments.Domain.Citas.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nuget.Persistence;

namespace MedicalAppointments.Persistence.Citas.Configurations;

public class DocumentoClinicoConfiguration : IEntityTypeConfiguration<DocumentoClinico>
{
    public void Configure(EntityTypeBuilder<DocumentoClinico> builder)
    {
        builder.ToTable("DocumentosClinicos", DatabaseSchemas.Citas);

        builder.HasKey(d => d.DocumentoID);
        builder.Property(d => d.DocumentoID).ValueGeneratedOnAdd();

        builder.Property(d => d.CitaID).IsRequired();
        builder.Property(d => d.NombreArchivo).IsRequired().HasMaxLength(255);
        builder.Property(d => d.TipoContenido).IsRequired().HasMaxLength(150);
        builder.Property(d => d.Categoria).IsRequired().HasMaxLength(100);
        builder.Property(d => d.Descripcion).HasMaxLength(500);
        builder.Property(d => d.Contenido).IsRequired();
        builder.Property(d => d.TamanoBytes).IsRequired();
        builder.Property(d => d.NombreMedico).HasMaxLength(200);
        builder.Property(d => d.FechaCarga).IsRequired().HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne<Cita>()
            .WithMany()
            .HasForeignKey(d => d.CitaID)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(d => d.UsuarioCargaID)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(d => d.CitaID)
            .HasDatabaseName("IX_DocumentosClinicos_CitaID");
    }
}
