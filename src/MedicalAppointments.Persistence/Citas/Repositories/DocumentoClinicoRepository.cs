using MedicalAppointments.Domain.Citas.Entities;
using MedicalAppointments.Domain.Citas.Interfaces;
using MedicalAppointments.Persistence.Citas.Context;
using Nuget.Persistence.Implementations;

namespace MedicalAppointments.Persistence.Citas.Repositories;

public class DocumentoClinicoRepository : Repository<DocumentoClinico, long>, IDocumentoClinicoRepository
{
    public DocumentoClinicoRepository(CitasDbContext context) : base(context)
    {
    }
}
