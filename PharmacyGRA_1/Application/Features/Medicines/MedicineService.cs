using PharmacyProjectGRA.Application.Abstractions.Medicines;
using PharmacyProjectGRA.Application.Common;
using PharmacyProjectGRA.Application.DTOs.Medicines;
using PharmacyProjectGRA.Application.Features.Medicines.Commands;
using PharmacyProjectGRA.Domain.Repositories;
using PharmacyProjectGRA.Domain.Common;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;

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

    public async Task<MedicineDto> UpdateLocalizationAsync(
        Guid id,
        UpdateMedicineLocalizationRequest request,
        CancellationToken cancellationToken = default)
    {
        var medicine = await medicineRepository.GetTrackedByIdAsync(id, cancellationToken)
            ?? throw new KeyNotFoundException("Medicine was not found.");

        medicine.ArabicName = Clean(request.ArabicName);
        medicine.ArabicNameNormalized = NormalizeOrNull(medicine.ArabicName);
        medicine.ArabicScientificName = Clean(request.ArabicScientificName);
        medicine.ArabicScientificNameNormalized = NormalizeOrNull(medicine.ArabicScientificName);

        foreach (var input in request.Aliases)
        {
            var value = input.Value.Trim();
            var normalized = MedicineNameNormalizer.Normalize(value);
            if (normalized.Length == 0 || medicine.Aliases.Any(x =>
                    x.Language.Equals(input.Language, StringComparison.OrdinalIgnoreCase) &&
                    x.NormalizedValue == normalized))
            {
                continue;
            }

            var alias = new MedicineAlias
            {
                MedicineId = medicine.Id,
                Value = value,
                NormalizedValue = normalized,
                Language = input.Language.ToLowerInvariant(),
                AliasType = input.AliasType,
                Source = MedicineAliasSources.Admin,
                IsVerified = true
            };
            medicine.Aliases.Add(alias);
            await medicineRepository.AddAliasAsync(alias, cancellationToken);
        }

        await medicineRepository.SaveChangesAsync(cancellationToken);
        return medicine.ToDto();
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? NormalizeOrNull(string? value)
    {
        var normalized = MedicineNameNormalizer.Normalize(value);
        return normalized.Length == 0 ? null : normalized;
    }
}
