using MedicalAppointments.Notifications.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Nuget.Persistence;

namespace MedicalAppointments.Notifications.Persistence.Context;

public class NotificationsDbContext : DbContext
{
    public NotificationsDbContext(DbContextOptions<NotificationsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Notificacion> Notificaciones => Set<Notificacion>();
    public DbSet<Canal> Canales => Set<Canal>();
    public DbSet<EstadoNotificacion> EstadosNotificacion => Set<EstadoNotificacion>();
    public DbSet<TipoNotificacion> TiposNotificacion => Set<TipoNotificacion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema(DatabaseSchemas.Notificaciones);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(NotificationsDbContext).Assembly);
    }
}
