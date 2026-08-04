using PharmacyProjectGRA.Application.Common;
using PharmacyProjectGRA.Application.DTOs.Medicines;
using PharmacyProjectGRA.Application.Features.Medicines.Commands;

namespace PharmacyProjectGRA.Application.Abstractions.Medicines;

public interface IMedicineService
{
    Task<PagedResult<MedicineDto>> GetPagedAsync(MedicineQueryRequest request, CancellationToken cancellationToken = default);
    Task<MedicineDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<MedicineDto> CreateAsync(CreateMedicineCommand command, CancellationToken cancellationToken = default);
    Task<MedicineDto> UpdateLocalizationAsync(Guid id, UpdateMedicineLocalizationRequest request, CancellationToken cancellationToken = default);
}
