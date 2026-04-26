using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Users;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Application.Validators.Users;

public class UserMedicineRequestQueryRequestValidator : AbstractValidator<UserMedicineRequestQueryRequest>
{
    public UserMedicineRequestQueryRequestValidator()
    {
        RuleFor(x => x.Take).InclusiveBetween(1, 100);
        RuleFor(x => x.Status)
            .Must(x => string.IsNullOrWhiteSpace(x) || MedicineRequestStatuses.All.Contains(x))
            .WithMessage("Invalid request status.");
    }
}
