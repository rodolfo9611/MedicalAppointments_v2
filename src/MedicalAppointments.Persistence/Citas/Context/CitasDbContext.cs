using MedicalAppointments.Domain.Citas.Entities;
using Microsoft.EntityFrameworkCore;
using Nuget.Persistence;

namespace MedicalAppointments.Persistence.Citas.Context;

public class CitasDbContext : DbContext
{
    public CitasDbContext(DbContextOptions<CitasDbContext> options) : base(options) { }

    public DbSet<Cita> Citas => Set<Cita>();
    public DbSet<EstadoCita> EstadosCita => Set<EstadoCita>();
    public DbSet<DocumentoClinico> DocumentosClinicos => Set<DocumentoClinico>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<UsuarioRol> UsuarioRoles => Set<UsuarioRol>();
    public DbSet<Rol> Roles => Set<Rol>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema(DatabaseSchemas.Citas);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CitasDbContext).Assembly);
    }
}
