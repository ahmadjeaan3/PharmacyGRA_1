using PharmacyProjectGRA.Application.Abstractions.Medicines;
using PharmacyProjectGRA.Application.Common;
using PharmacyProjectGRA.Application.DTOs.Medicines;
using PharmacyProjectGRA.Application.Features.Medicines.Commands;
using PharmacyProjectGRA.Domain.Repositories;

namespace PharmacyProjectGRA.Application.Features.Medicines;

public class MedicineService(IMedicineRepository medicineRepository) : IMedicineService
{
    public async Task<PagedResult<MedicineDto>> GetPagedAsync(MedicineQueryRequest request, CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await medicineRepository.GetPagedAsync(
            request.SearchTerm,
            request.PageNumber,
            request.PageSize,
            cancellationToken);

        return new PagedResult<MedicineDto>
        {
            Items = items.Select(x => x.ToDto()).ToList(),
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling(totalCount / (double)request.PageSize)
        };
    }

    public async Task<MedicineDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var medicine = await medicineRepository.GetByIdAsync(id, cancellationToken);
        return medicine?.ToDto();
    }

    public async Task<MedicineDto> CreateAsync(CreateMedicineCommand command, CancellationToken cancellationToken = default)
    {
        var medicine = command.ToEntity();
        await medicineRepository.AddAsync(medicine, cancellationToken);
        await medicineRepository.SaveChangesAsync(cancellationToken);
        return medicine.ToDto();
    }
}
