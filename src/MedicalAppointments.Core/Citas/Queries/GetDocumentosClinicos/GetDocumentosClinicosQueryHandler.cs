using MediatR;
using MedicalAppointments.Domain.Citas.DTOs;
using MedicalAppointments.Domain.Citas.Interfaces;

namespace MedicalAppointments.Core.Citas.Queries.GetDocumentosClinicos;

public sealed class GetDocumentosClinicosQueryHandler : IRequestHandler<GetDocumentosClinicosQuery, List<DocumentoClinicoDto>>
{
    private readonly IDocumentoClinicoRepository _documentos;

    public GetDocumentosClinicosQueryHandler(IDocumentoClinicoRepository documentos)
    {
        _documentos = documentos;
    }

    public async Task<List<DocumentoClinicoDto>> Handle(GetDocumentosClinicosQuery request, CancellationToken cancellationToken)
    {
        var documentos = await _documentos.GetAllAsync(false);
        return documentos
            .Where(d => d.CitaID == request.CitaID)
            .OrderByDescending(d => d.FechaCarga)
            .Select(d => new DocumentoClinicoDto
            {
                DocumentoID = d.DocumentoID,
                CitaID = d.CitaID,
                NombreArchivo = d.NombreArchivo,
                TipoContenido = d.TipoContenido,
                Categoria = d.Categoria,
                Descripcion = d.Descripcion,
                TamanoBytes = d.TamanoBytes,
                NombreMedico = d.NombreMedico,
                FechaCarga = d.FechaCarga
            })
            .ToList();
    }
}
