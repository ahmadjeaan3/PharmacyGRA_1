using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;

namespace PharmacyProjectGRA.Application.Validators.Pharmacies;

public class AddPharmacyInventoryBatchRequestValidator : AbstractValidator<AddPharmacyInventoryBatchRequest>
{
    public AddPharmacyInventoryBatchRequestValidator()
    {
        RuleFor(x => x.Items).NotEmpty().Must(x => x.Count <= 100)
            .WithMessage("يمكن إضافة 100 دواء كحد أقصى في العملية الواحدة.");
        RuleFor(x => x.Items).Must(x => x.Select(item => item.MedicineId).Distinct().Count() == x.Count)
            .WithMessage("لا يمكن أن تتضمن الدفعة الدواء نفسه أكثر من مرة.");
        RuleForEach(x => x.Items).SetValidator(new UpsertPharmacyInventoryRequestValidator());
    }
}
