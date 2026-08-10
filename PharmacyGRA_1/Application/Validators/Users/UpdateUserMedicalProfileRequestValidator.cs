using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Users;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Application.Validators.Users;

public class UpdateUserMedicalProfileRequestValidator : AbstractValidator<UpdateUserMedicalProfileRequest>
{
    public UpdateUserMedicalProfileRequestValidator()
    {
        RuleFor(x => x.Allergies).NotNull();
        RuleFor(x => x.ChronicConditions).NotNull();
        RuleFor(x => x.CurrentMedications).NotNull();
        RuleFor(x => x.DateOfBirth)
            .Must(date => !date.HasValue || date.Value <= DateOnly.FromDateTime(DateTime.UtcNow))
            .WithMessage("Date of birth cannot be in the future.");

        RuleFor(x => x.BloodType)
            .Must(value => string.IsNullOrWhiteSpace(value) || BloodTypes.All.Contains(value.Trim().ToUpperInvariant()))
            .WithMessage("Blood type is invalid.");

        RuleForEach(x => x.Allergies)
            .NotEmpty()
            .MaximumLength(150);

        RuleForEach(x => x.ChronicConditions)
            .NotEmpty()
            .MaximumLength(150);

        RuleForEach(x => x.CurrentMedications)
            .NotEmpty()
            .MaximumLength(150);

        RuleFor(x => x.Allergies.Count)
            .LessThanOrEqualTo(20)
            .WithMessage("A maximum of 20 allergies can be stored.")
            .When(x => x.Allergies is not null);

        RuleFor(x => x.ChronicConditions.Count)
            .LessThanOrEqualTo(20)
            .WithMessage("A maximum of 20 chronic conditions can be stored.")
            .When(x => x.ChronicConditions is not null);

        RuleFor(x => x.CurrentMedications.Count)
            .LessThanOrEqualTo(30)
            .WithMessage("A maximum of 30 current medications can be stored.")
            .When(x => x.CurrentMedications is not null);

        RuleFor(x => x.EmergencyContactName)
            .MaximumLength(150);

        RuleFor(x => x.EmergencyContactPhoneNumber)
            .MaximumLength(30)
            .Matches(@"^\+?[0-9\s()\-]{7,30}$")
            .When(x => !string.IsNullOrWhiteSpace(x.EmergencyContactPhoneNumber))
            .WithMessage("Emergency contact phone number is invalid.");

        RuleFor(x => x)
            .Must(x => string.IsNullOrWhiteSpace(x.EmergencyContactName) ==
                       string.IsNullOrWhiteSpace(x.EmergencyContactPhoneNumber))
            .WithMessage("Emergency contact name and phone number must be provided together.");

        RuleFor(x => x.EmergencyNotes)
            .MaximumLength(1000);
    }
}
