using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Application.Validators.Pharmacies;

public class PharmacyInventoryQueryRequestValidator : AbstractValidator<PharmacyInventoryQueryRequest>
{
    public PharmacyInventoryQueryRequestValidator()
    {
        RuleFor(x => x.SearchTerm).MaximumLength(200);
        RuleFor(x => x.ExpiringWithinDays).InclusiveBetween(0, 3650).When(x => x.ExpiringWithinDays.HasValue);
        RuleFor(x => x.StockStatus)
            .Must(status => string.IsNullOrWhiteSpace(status) ||
                status.Equals(InventoryStockStatuses.InStock, StringComparison.OrdinalIgnoreCase) ||
                status.Equals(InventoryStockStatuses.LowStock, StringComparison.OrdinalIgnoreCase) ||
                status.Equals(InventoryStockStatuses.OutOfStock, StringComparison.OrdinalIgnoreCase) ||
                status.Equals(InventoryStockStatuses.Expired, StringComparison.OrdinalIgnoreCase))
            .WithMessage("StockStatus must be InStock, LowStock, OutOfStock, or Expired.");
    }
}
