using MediatR;

namespace MedicalAppointments.Core.Citas.Commands.EliminarDocumentoClinico;

public sealed record EliminarDocumentoClinicoCommand(long DocumentoID) : IRequest<bool>;
