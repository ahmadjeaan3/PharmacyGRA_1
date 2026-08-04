using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Medicines;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Application.Validators.Medicines;

public sealed class UpdateMedicineLocalizationRequestValidator : AbstractValidator<UpdateMedicineLocalizationRequest>
{
    public UpdateMedicineLocalizationRequestValidator()
    {
        RuleFor(x => x.ArabicName).MaximumLength(500);
        RuleFor(x => x.ArabicScientificName).MaximumLength(2000);
        RuleFor(x => x.Aliases).Cascade(CascadeMode.Stop).NotNull().Must(x => x.Count <= 50)
            .WithMessage("A maximum of 50 aliases can be submitted at once.");
        RuleForEach(x => x.Aliases).ChildRules(alias =>
        {
            alias.RuleFor(x => x.Value).NotEmpty().MaximumLength(500);
            alias.RuleFor(x => x.Language).Must(MedicineAliasLanguages.All.Contains)
                .WithMessage("Alias language must be ar or en.");
            alias.RuleFor(x => x.AliasType).Must(MedicineAliasTypes.All.Contains)
                .WithMessage("Unsupported medicine alias type.");
        });
    }
}
