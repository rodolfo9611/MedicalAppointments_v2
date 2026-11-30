using MediatR;
using MedicalAppointments.Domain.Citas.Interfaces;

namespace MedicalAppointments.Core.Citas.Commands.EliminarDocumentoClinico;

public sealed class EliminarDocumentoClinicoCommandHandler : IRequestHandler<EliminarDocumentoClinicoCommand, bool>
{
    private readonly IDocumentoClinicoRepository _documentos;

    public EliminarDocumentoClinicoCommandHandler(IDocumentoClinicoRepository documentos)
    {
        _documentos = documentos;
    }

    public async Task<bool> Handle(EliminarDocumentoClinicoCommand request, CancellationToken cancellationToken)
    {
        var documento = await _documentos.GetByIdAsync(request.DocumentoID);
        if (documento is null)
            return false;

        await _documentos.DeleteAsync(documento);
        return true;
    }
}
