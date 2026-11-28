using MediatR;
using MedicalAppointments.Domain.Citas.DTOs;

namespace MedicalAppointments.Core.Citas.Commands.SubirDocumentoClinico;

public sealed record SubirDocumentoClinicoCommand(
    long CitaID,
    string NombreArchivo,
    string TipoContenido,
    string Categoria,
    string? Descripcion,
    byte[] Contenido,
    string? NombreMedico,
    int? UsuarioCargaID) : IRequest<DocumentoClinicoDto?>;
