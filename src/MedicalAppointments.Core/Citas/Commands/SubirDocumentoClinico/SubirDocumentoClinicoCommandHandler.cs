using MediatR;
using MedicalAppointments.Domain.Citas.DTOs;
using MedicalAppointments.Domain.Citas.Entities;
using MedicalAppointments.Domain.Citas.Integration;
using MedicalAppointments.Domain.Citas.Interfaces;

namespace MedicalAppointments.Core.Citas.Commands.SubirDocumentoClinico;

public sealed class SubirDocumentoClinicoCommandHandler : IRequestHandler<SubirDocumentoClinicoCommand, DocumentoClinicoDto?>
{
    private const long TamanoMaximoBytes = 10L * 1024 * 1024;

    private static readonly string[] ExtensionesPermitidas =
        { ".pdf", ".png", ".jpg", ".jpeg", ".doc", ".docx", ".txt" };

    private readonly IDocumentoClinicoRepository _documentos;
    private readonly ICitaRepository _citas;
    private readonly IHistorialClinicoClient _historial;

    public SubirDocumentoClinicoCommandHandler(
        IDocumentoClinicoRepository documentos,
        ICitaRepository citas,
        IHistorialClinicoClient historial)
    {
        _documentos = documentos;
        _citas = citas;
        _historial = historial;
    }

    public async Task<DocumentoClinicoDto?> Handle(SubirDocumentoClinicoCommand request, CancellationToken cancellationToken)
    {
        var cita = await _citas.GetByIdAsync(request.CitaID);
        if (cita is null)
            return null;

        if (request.Contenido is null || request.Contenido.Length == 0)
            throw new ArgumentException("El archivo está vacío.");

        if (request.Contenido.LongLength > TamanoMaximoBytes)
            throw new ArgumentException("El archivo supera el tamaño máximo de 10 MB.");

        var extension = Path.GetExtension(request.NombreArchivo).ToLowerInvariant();
        if (!ExtensionesPermitidas.Contains(extension))
            throw new ArgumentException("Formato no permitido. Use PDF, imágenes, Word o TXT.");

        var categoria = string.IsNullOrWhiteSpace(request.Categoria) ? "ResultadoExamen" : request.Categoria.Trim();

        var entidad = new DocumentoClinico
        {
            CitaID = request.CitaID,
            NombreArchivo = Path.GetFileName(request.NombreArchivo),
            TipoContenido = string.IsNullOrWhiteSpace(request.TipoContenido)
                ? "application/octet-stream"
                : request.TipoContenido,
            Categoria = categoria,
            Descripcion = request.Descripcion?.Trim(),
            Contenido = request.Contenido,
            TamanoBytes = request.Contenido.LongLength,
            NombreMedico = string.IsNullOrWhiteSpace(request.NombreMedico)
                ? cita.NombreMedico
                : request.NombreMedico.Trim(),
            FechaCarga = DateTime.UtcNow,
            UsuarioCargaID = request.UsuarioCargaID
        };

        var id = await _documentos.AddAsync(entidad);

        try
        {
            await _historial.RegistrarEventoAsync(new EventoHistorialRequest(
                cita.PacienteID,
                "DocumentoClinico",
                $"Se cargó el documento {entidad.NombreArchivo} ({categoria}).",
                $"documento-{id}",
                entidad.FechaCarga,
                cita.CitaID),
                cancellationToken);
        }
        catch
        {
            // El documento ya quedó persistido; el historial es un registro auxiliar.
        }

        return new DocumentoClinicoDto
        {
            DocumentoID = id,
            CitaID = entidad.CitaID,
            NombreArchivo = entidad.NombreArchivo,
            TipoContenido = entidad.TipoContenido,
            Categoria = entidad.Categoria,
            Descripcion = entidad.Descripcion,
            TamanoBytes = entidad.TamanoBytes,
            NombreMedico = entidad.NombreMedico,
            FechaCarga = entidad.FechaCarga
        };
    }
}
