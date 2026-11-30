using MedicalAppointments.Notifications.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nuget.Persistence;

namespace MedicalAppointments.Notifications.Persistence.Configurations;

public class NotificacionConfiguration : IEntityTypeConfiguration<Notificacion>
{
    public void Configure(EntityTypeBuilder<Notificacion> builder)
    {
        builder.ToTable("Notificaciones", DatabaseSchemas.Notificaciones);

        builder.HasKey(n => n.NotificacionID);
        builder.Property(n => n.NotificacionID).ValueGeneratedOnAdd();
        builder.Property(n => n.CitaID).IsRequired();
        builder.Property(n => n.PacienteID).IsRequired();
        builder.Property(n => n.PacienteNombre).HasMaxLength(150).IsRequired();
        builder.Property(n => n.Destinatario).HasMaxLength(100).IsRequired();

        builder.Property(n => n.Canal)
               .HasMaxLength(30)
               .IsRequired()
               .HasDefaultValue("WhatsApp");

        builder.Property(n => n.Mensaje).HasMaxLength(500).IsRequired();
        builder.Property(n => n.FechaRegistro).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.Property(n => n.Estado)
               .HasMaxLength(30)
               .IsRequired()
               .HasDefaultValue("Pendiente");

        builder.Property(n => n.Intentos).HasDefaultValue(0);
        builder.Property(n => n.DetalleRespuesta).HasMaxLength(500);

        builder.Property(n => n.TipoNotificacion)
               .HasConversion<string>()
               .HasMaxLength(30)
               .IsRequired();

        builder.Property(n => n.RecetaMedicaID);

        builder.HasOne<Canal>()
               .WithMany()
               .HasForeignKey(n => n.Canal)
               .HasPrincipalKey(c => c.Codigo)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<EstadoNotificacion>()
               .WithMany()
               .HasForeignKey(n => n.Estado)
               .HasPrincipalKey(e => e.Codigo)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(n => new { n.CitaID, n.TipoNotificacion })
               .IsUnique()
               .HasDatabaseName("IX_Notificaciones_CitaID_Tipo");

        builder.HasIndex(n => n.Estado)
               .HasDatabaseName("IX_Notificaciones_Estado");

        builder.HasIndex(n => n.TipoNotificacion)
               .HasDatabaseName("IX_Notificaciones_TipoNotificacion");
    }
}
