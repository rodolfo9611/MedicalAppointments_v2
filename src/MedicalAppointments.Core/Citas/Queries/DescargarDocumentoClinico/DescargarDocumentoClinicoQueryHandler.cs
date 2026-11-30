using MediatR;
using MedicalAppointments.Domain.Citas.Interfaces;

namespace MedicalAppointments.Core.Citas.Queries.DescargarDocumentoClinico;

public sealed class DescargarDocumentoClinicoQueryHandler
    : IRequestHandler<DescargarDocumentoClinicoQuery, (byte[] Contenido, string NombreArchivo, string TipoContenido)?>
{
    private readonly IDocumentoClinicoRepository _documentos;

    public DescargarDocumentoClinicoQueryHandler(IDocumentoClinicoRepository documentos)
    {
        _documentos = documentos;
    }

    public async Task<(byte[] Contenido, string NombreArchivo, string TipoContenido)?> Handle(
        DescargarDocumentoClinicoQuery request,
        CancellationToken cancellationToken)
    {
        var documento = await _documentos.GetByIdAsync(request.DocumentoID);
        if (documento is null)
            return null;

        return (documento.Contenido, documento.NombreArchivo, documento.TipoContenido);
    }
}
