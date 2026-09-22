using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Auth;
using PharmacyProjectGRA.Application.Validation;

namespace PharmacyProjectGRA.Application.Validators.Auth;

public sealed class RegisterWarehouseRequestValidator : AbstractValidator<RegisterWarehouseRequest>
{
    public RegisterWarehouseRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().Length(2, 150)
            .Must(FieldValidation.IsValidPersonName).WithMessage("Full name contains invalid characters.");
        RuleFor(x => x.Email).NotEmpty().MaximumLength(254).EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8)
            .Matches(@"[A-Z]").Matches(@"[a-z]").Matches(@"\d").Matches(@"[^a-zA-Z0-9]");
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(30)
            .Must(FieldValidation.IsValidSyrianPhoneNumber).WithMessage("Phone number is invalid.");
        RuleFor(x => x.WarehouseName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.LicenseNumber).NotEmpty().MaximumLength(100);
        RuleFor(x => x.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Area).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Address).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90).When(x => x.Latitude.HasValue);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180).When(x => x.Longitude.HasValue);
        RuleFor(x => x).Must(x => x.Latitude.HasValue == x.Longitude.HasValue)
            .WithMessage("Latitude and longitude must be provided together.");
        RuleFor(x => x.MinimumOrderAmount).InclusiveBetween(0, 1_000_000_000);
        RuleFor(x => x.DeliveryFee).InclusiveBetween(0, 100_000_000);
    }
}
