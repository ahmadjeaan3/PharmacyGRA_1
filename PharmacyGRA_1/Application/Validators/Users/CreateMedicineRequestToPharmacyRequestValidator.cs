using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Users;

namespace PharmacyProjectGRA.Application.Validators.Users;

public class CreateMedicineRequestToPharmacyRequestValidator : AbstractValidator<CreateMedicineRequestToPharmacyRequest>
{
    public CreateMedicineRequestToPharmacyRequestValidator()
    {
        RuleFor(x => x.MedicineId).NotEmpty();
        RuleFor(x => x.RequestedQuantity).InclusiveBetween(1, 1000);
        RuleFor(x => x.Note).MaximumLength(1000);
    }
}
