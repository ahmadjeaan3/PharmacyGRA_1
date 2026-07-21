using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Donations;
namespace PharmacyProjectGRA.Application.Validators.Donations;

public class CreateMedicineAssistanceRequestValidator : AbstractValidator<CreateMedicineAssistanceRequest>
{
    public CreateMedicineAssistanceRequestValidator()
    {
        RuleFor(x => x.MedicineId).NotEmpty();
        RuleFor(x => x.RequestedPackageCount).InclusiveBetween(1, 1000);
        RuleFor(x => x.NeededBeforeUtc)
            .Must(date => !date.HasValue || date.Value.Date >= DateTime.UtcNow.Date)
            .WithMessage("Needed before date cannot be in the past.");
        RuleFor(x => x.Notes).MaximumLength(1000);
        RuleFor(x => x)
            .Must(x => x.TargetOrganizationId.HasValue || x.CampaignId.HasValue)
            .WithMessage("A target organization or campaign must be selected.");
    }
}
