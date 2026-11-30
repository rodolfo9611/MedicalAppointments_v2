using MediatR;
using MedicalAppointments.Domain.Citas.DTOs;

namespace MedicalAppointments.Core.Citas.Queries.GetDocumentosClinicos;

public sealed record GetDocumentosClinicosQuery(long CitaID) : IRequest<List<DocumentoClinicoDto>>;
