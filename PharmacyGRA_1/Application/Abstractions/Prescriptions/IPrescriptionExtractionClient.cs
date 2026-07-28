using PharmacyProjectGRA.Application.DTOs.Prescriptions;

namespace PharmacyProjectGRA.Application.Abstractions.Prescriptions;

public interface IPrescriptionExtractionClient
{
    Task<PrescriptionExtractionDto?> ExtractAsync(
        byte[] content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default);
}
