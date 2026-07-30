using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Donations;
namespace PharmacyProjectGRA.Application.Validators.Donations;

public class CreateMedicineDonationOfferRequestValidator : AbstractValidator<CreateMedicineDonationOfferRequest>
{
    public CreateMedicineDonationOfferRequestValidator()
    {
        RuleFor(x => x.MedicineId).NotEmpty();
        RuleFor(x => x.ReviewingPharmacyId).NotEmpty();
        RuleFor(x => x.PackageCount).InclusiveBetween(1, 1000);
        RuleFor(x => x.ExpiryDateUtc)
            .Must(date => !date.HasValue || date.Value.Date > DateTime.UtcNow.Date)
            .WithMessage("Expiry date must be in the future.");
        RuleFor(x => x.Notes).MaximumLength(1000);
        RuleFor(x => x)
            .Must(x => x.TargetOrganizationId.HasValue || x.CampaignId.HasValue)
            .WithMessage("A target organization or campaign must be selected.");
    }
}
