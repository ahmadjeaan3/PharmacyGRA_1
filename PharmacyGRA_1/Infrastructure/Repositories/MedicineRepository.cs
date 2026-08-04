using Microsoft.EntityFrameworkCore;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Domain.Repositories;
using PharmacyProjectGRA.Infrastructure.Persistence;

namespace PharmacyProjectGRA.Infrastructure.Repositories;

public class MedicineRepository(PharmacyDbContext context) : IMedicineRepository
{
    public async Task<(IReadOnlyList<Medicine> Items, int TotalCount)> GetPagedAsync(
        string? searchTerm,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = context.Medicines.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var normalizedSearch = searchTerm.Trim();
            var normalizedName = PharmacyProjectGRA.Domain.Common.MedicineNameNormalizer.Normalize(normalizedSearch);
            query = query.Where(x =>
                x.Name.Contains(normalizedSearch) ||
                (x.ArabicName != null && x.ArabicName.Contains(normalizedSearch)) ||
                (normalizedName.Length > 0 && x.ArabicNameNormalized != null && x.ArabicNameNormalized.Contains(normalizedName)) ||
                (x.ScientificName != null && x.ScientificName.Contains(normalizedSearch)) ||
                (x.ArabicScientificName != null && x.ArabicScientificName.Contains(normalizedSearch)) ||
                (normalizedName.Length > 0 && x.Aliases.Any(alias => alias.NormalizedValue.Contains(normalizedName))) ||
                (x.Manufacturer != null && x.Manufacturer.Contains(normalizedSearch)));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Include(x => x.Aliases)
            .OrderBy(x => x.Name)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<Medicine?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await context.Medicines
            .AsNoTracking()
            .Include(x => x.Aliases)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<Medicine?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await context.Medicines
            .Include(x => x.Aliases)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task AddAsync(Medicine medicine, CancellationToken cancellationToken = default) =>
        await context.Medicines.AddAsync(medicine, cancellationToken);

    public async Task AddAliasAsync(MedicineAlias alias, CancellationToken cancellationToken = default) =>
        await context.MedicineAliases.AddAsync(alias, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);
}
