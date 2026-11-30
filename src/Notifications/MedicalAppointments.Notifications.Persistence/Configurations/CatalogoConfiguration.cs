using MedicalAppointments.Notifications.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nuget.Persistence;

namespace MedicalAppointments.Notifications.Persistence.Configurations;

public class CanalConfiguration : IEntityTypeConfiguration<Canal>
{
    public void Configure(EntityTypeBuilder<Canal> builder)
    {
        builder.ToTable("Canales", DatabaseSchemas.Notificaciones);
        builder.HasKey(c => c.Codigo);
        builder.Property(c => c.Codigo).HasMaxLength(30).IsRequired();
        builder.Property(c => c.Nombre).HasMaxLength(100).IsRequired();

        builder.HasData(
            new Canal { Codigo = "WhatsApp", Nombre = "WhatsApp" },
            new Canal { Codigo = "SMS", Nombre = "SMS" },
            new Canal { Codigo = "Email", Nombre = "Correo electrónico" });
    }
}

public class EstadoNotificacionConfiguration : IEntityTypeConfiguration<EstadoNotificacion>
{
    public void Configure(EntityTypeBuilder<EstadoNotificacion> builder)
    {
        builder.ToTable("EstadosNotificacion", DatabaseSchemas.Notificaciones);
        builder.HasKey(e => e.Codigo);
        builder.Property(e => e.Codigo).HasMaxLength(30).IsRequired();
        builder.Property(e => e.Nombre).HasMaxLength(100).IsRequired();

        builder.HasData(
            new EstadoNotificacion { Codigo = "Pendiente", Nombre = "Pendiente" },
            new EstadoNotificacion { Codigo = "Enviado", Nombre = "Enviado" },
            new EstadoNotificacion { Codigo = "Fallido", Nombre = "Fallido" });
    }
}

public class TipoNotificacionConfiguration : IEntityTypeConfiguration<TipoNotificacion>
{
    public void Configure(EntityTypeBuilder<TipoNotificacion> builder)
    {
        builder.ToTable("TiposNotificacion", DatabaseSchemas.Notificaciones);
        builder.HasKey(t => t.Codigo);
        builder.Property(t => t.Codigo).HasMaxLength(30).IsRequired();
        builder.Property(t => t.Nombre).HasMaxLength(100).IsRequired();

        builder.HasData(
            new TipoNotificacion { Codigo = "RecordatorioCita", Nombre = "Recordatorio de cita" },
            new TipoNotificacion { Codigo = "ReprogramacionCita", Nombre = "Reprogramación de cita" },
            new TipoNotificacion { Codigo = "RecetaEmitida", Nombre = "Receta emitida" },
            new TipoNotificacion { Codigo = "RecetaAnulada", Nombre = "Receta anulada" });
    }
}
