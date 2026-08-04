using PharmacyProjectGRA.Domain.Entities;

namespace PharmacyProjectGRA.Domain.Repositories;

public interface IMedicineRepository
{
    Task<(IReadOnlyList<Medicine> Items, int TotalCount)> GetPagedAsync(
        string? searchTerm,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<Medicine?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Medicine?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(Medicine medicine, CancellationToken cancellationToken = default);
    Task AddAliasAsync(MedicineAlias alias, CancellationToken cancellationToken = default);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
