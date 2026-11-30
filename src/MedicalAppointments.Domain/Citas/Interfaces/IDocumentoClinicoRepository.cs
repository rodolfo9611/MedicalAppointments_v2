using MedicalAppointments.Domain.Citas.Entities;
using Nuget.Persistence.Abstractions;

namespace MedicalAppointments.Domain.Citas.Interfaces;

public interface IDocumentoClinicoRepository : IRepository<DocumentoClinico, long>
{
}
