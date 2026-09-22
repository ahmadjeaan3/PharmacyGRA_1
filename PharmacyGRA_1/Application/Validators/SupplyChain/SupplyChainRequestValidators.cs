using FluentValidation;
using PharmacyProjectGRA.Application.DTOs.SupplyChain;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Application.Validators.SupplyChain;

public sealed class UpsertMedicineBatchRequestValidator : AbstractValidator<UpsertMedicineBatchRequest>
{
    public UpsertMedicineBatchRequestValidator()
    {
        RuleFor(x => x.MedicineId).NotEmpty();
        RuleFor(x => x.BatchNumber).NotEmpty().MaximumLength(100);
        RuleFor(x => x.QuantityAvailable).GreaterThanOrEqualTo(0);
        RuleFor(x => x.PurchasePrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.WholesalePrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ExpiryDateUtc).GreaterThan(DateTime.UtcNow.Date);
        RuleFor(x => x.StorageLocation).NotEmpty().MaximumLength(100);
        RuleFor(x => x).Must(x => x.ProductionDateUtc is null ||
                                  x.ProductionDateUtc.Value.Date <= x.ExpiryDateUtc.Date)
            .WithMessage("تاريخ الإنتاج يجب أن يسبق تاريخ انتهاء الصلاحية.");
    }
}

public sealed class CreateSupplyOrderRequestValidator : AbstractValidator<CreateSupplyOrderRequest>
{
    public CreateSupplyOrderRequestValidator()
    {
        RuleFor(x => x.WarehouseProfileId).NotEmpty();
        RuleFor(x => x.Items).NotNull().NotEmpty().Must(x => x.Count <= 100)
            .WithMessage("لا يمكن أن يحتوي الطلب على أكثر من 100 صنف.");
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(x => x.MedicineId).NotEmpty();
            item.RuleFor(x => x.Quantity).InclusiveBetween(1, 100_000);
        });
        RuleFor(x => x.Items).Must(items => items is not null &&
                                           items.Select(x => x.MedicineId).Distinct().Count() == items.Count)
            .WithMessage("لا يجوز تكرار الدواء نفسه ضمن الطلب.");
        RuleFor(x => x.Note).MaximumLength(1000);
    }
}

public sealed class UpdateSupplyOrderStatusRequestValidator : AbstractValidator<UpdateSupplyOrderStatusRequest>
{
    public UpdateSupplyOrderStatusRequestValidator()
    {
        RuleFor(x => x.Status).Must(status => status is
            SupplyOrderStatuses.Accepted or SupplyOrderStatuses.Preparing or
            SupplyOrderStatuses.ReadyForDispatch or SupplyOrderStatuses.Rejected or
            SupplyOrderStatuses.Cancelled).WithMessage("حالة الطلب غير مدعومة.");
        RuleFor(x => x.Note).MaximumLength(1000);
    }
}

public sealed class AssignShipmentRequestValidator : AbstractValidator<AssignShipmentRequest>
{
    public AssignShipmentRequestValidator()
    {
        RuleFor(x => x.RepresentativeProfileId).NotEmpty();
        RuleFor(x => x.PackageCount).InclusiveBetween(1, 10_000);
    }
}

public sealed class UpdateShipmentStatusRequestValidator : AbstractValidator<UpdateShipmentStatusRequest>
{
    public UpdateShipmentStatusRequestValidator()
    {
        RuleFor(x => x.Status).Must(status => status is
            ShipmentStatuses.Loading or ShipmentStatuses.OutForDelivery or
            ShipmentStatuses.Arrived or ShipmentStatuses.Failed or ShipmentStatuses.Returned)
            .WithMessage("حالة الشحنة غير مدعومة.");
        RuleFor(x => x.Note).MaximumLength(1000);
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90).When(x => x.Latitude.HasValue);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180).When(x => x.Longitude.HasValue);
        RuleFor(x => x).Must(x => x.Latitude.HasValue == x.Longitude.HasValue)
            .WithMessage("يجب إرسال خط العرض وخط الطول معاً.");
    }
}

public sealed class ConfirmDeliveryRequestValidator : AbstractValidator<ConfirmDeliveryRequest>
{
    public ConfirmDeliveryRequestValidator()
    {
        RuleFor(x => x.QrToken).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ProofNote).MaximumLength(1000);
        RuleFor(x => x.PaymentChoice).Must(value => value is "Full" or "Partial" or "None");
        RuleFor(x => x.PaymentAmount).GreaterThan(0)
            .When(x => x.PaymentChoice == "Partial");
        RuleFor(x => x.PaymentMethod).Must(value => string.IsNullOrWhiteSpace(value) || value is
            SupplyPaymentMethods.CashOnDelivery or SupplyPaymentMethods.BankTransfer or
            SupplyPaymentMethods.Credit).WithMessage("طريقة الدفع غير مدعومة.");
    }
}

public sealed class UpdateSupplyInvoiceRequestValidator : AbstractValidator<UpdateSupplyInvoiceRequest>
{
    public UpdateSupplyInvoiceRequestValidator()
    {
        RuleFor(x => x.PaymentMethod).Must(value => value is
            SupplyPaymentMethods.CashOnDelivery or SupplyPaymentMethods.BankTransfer or
            SupplyPaymentMethods.Credit);
        RuleFor(x => x.DueAtUtc).GreaterThanOrEqualTo(DateTime.UtcNow.Date);
        RuleFor(x => x.DiscountAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.TaxAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.WarehouseNote).MaximumLength(1000);
    }
}

public sealed class RecordSupplyPaymentRequestValidator : AbstractValidator<RecordSupplyPaymentRequest>
{
    public RecordSupplyPaymentRequestValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Method).Must(value => value is
            SupplyPaymentMethods.CashOnDelivery or SupplyPaymentMethods.BankTransfer or
            SupplyPaymentMethods.Credit);
        RuleFor(x => x.ReferenceNumber).MaximumLength(100);
        RuleFor(x => x.Note).MaximumLength(1000);
    }
}

public sealed class CreateMedicineRecallRequestValidator : AbstractValidator<CreateMedicineRecallRequest>
{
    public CreateMedicineRecallRequestValidator()
    {
        RuleFor(x => x.MedicineBatchId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MinimumLength(5).MaximumLength(2000);
        RuleFor(x => x.Severity).Must(value => value is "Low" or "Medium" or "High" or "Critical")
            .WithMessage("درجة خطورة الاستدعاء غير مدعومة.");
    }
}
