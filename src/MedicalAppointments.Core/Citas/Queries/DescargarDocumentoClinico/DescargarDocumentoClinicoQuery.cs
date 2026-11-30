using MediatR;

namespace MedicalAppointments.Core.Citas.Queries.DescargarDocumentoClinico;

public sealed record DescargarDocumentoClinicoQuery(long DocumentoID)
    : IRequest<(byte[] Contenido, string NombreArchivo, string TipoContenido)?>;
