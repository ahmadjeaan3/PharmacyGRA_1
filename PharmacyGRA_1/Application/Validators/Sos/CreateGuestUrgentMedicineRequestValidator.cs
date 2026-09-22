using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Sos;
using PharmacyProjectGRA.Application.Validation;

namespace PharmacyProjectGRA.Application.Validators.Sos;

public sealed class CreateGuestUrgentMedicineRequestValidator : AbstractValidator<CreateGuestUrgentMedicineRequest>
{
    public CreateGuestUrgentMedicineRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().Length(2, 120)
            .Must(FieldValidation.IsValidPersonName).WithMessage("Full name contains invalid characters.");
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(30)
            .Must(FieldValidation.IsValidSyrianPhoneNumber).WithMessage("Phone number is invalid.");
        RuleFor(x => x.MedicineName).NotEmpty().Length(2, 200);
        RuleFor(x => x.Area).NotEmpty().Length(2, 200);
        RuleFor(x => x.Message).MaximumLength(500);
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90).When(x => x.Latitude.HasValue);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180).When(x => x.Longitude.HasValue);
        RuleFor(x => x.AccuracyMeters).InclusiveBetween(0, 50_000).When(x => x.AccuracyMeters.HasValue);
        RuleFor(x => x).Must(x => x.Latitude.HasValue == x.Longitude.HasValue)
            .WithMessage("Latitude and longitude must be provided together.");
        RuleFor(x => x.ShareContactAndLocation).Equal(true)
            .WithMessage("Consent to share contact and location is required.");
        RuleFor(x => x.Website).Empty().WithMessage("Invalid request.");
    }
}
