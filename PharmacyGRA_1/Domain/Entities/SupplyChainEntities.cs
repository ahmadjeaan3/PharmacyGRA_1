using PharmacyProjectGRA.Domain.Common;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Domain.Entities;

public class WarehouseProfile : BaseEntity
{
    public Guid AppUserId { get; set; }
    public string WarehouseName { get; set; } = string.Empty;
    public string LicenseNumber { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsApproved { get; set; }
    public string VerificationStatus { get; set; } = WarehouseVerificationStatuses.PendingReview;
    public string? ManualReviewNote { get; set; }
    public DateTime? ManuallyReviewedAtUtc { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public decimal MinimumOrderAmount { get; set; }
    public decimal DeliveryFee { get; set; }
    public AppUser AppUser { get; set; } = null!;
    public ICollection<MedicineBatch> MedicineBatches { get; set; } = [];
    public ICollection<WarehouseRepresentativeProfile> Representatives { get; set; } = [];
    public ICollection<PharmacySupplyOrder> SupplyOrders { get; set; } = [];
}

public class WarehouseRepresentativeProfile : BaseEntity
{
    public Guid AppUserId { get; set; }
    public Guid WarehouseProfileId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string? VehiclePlateNumber { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool IsAvailable { get; set; } = true;
    public string WorkingDays { get; set; } = "0,1,2,3,4,5,6";
    public TimeOnly? ShiftStart { get; set; }
    public TimeOnly? ShiftEnd { get; set; }
    public DateTime? AvailabilityChangedAtUtc { get; set; }
    public string? AvailabilityNote { get; set; }
    public AppUser AppUser { get; set; } = null!;
    public WarehouseProfile WarehouseProfile { get; set; } = null!;
}

public class MedicineBatch : BaseEntity
{
    public Guid WarehouseProfileId { get; set; }
    public Guid MedicineId { get; set; }
    public string BatchNumber { get; set; } = string.Empty;
    public int QuantityAvailable { get; set; }
    public int QuantityReserved { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal WholesalePrice { get; set; }
    public DateTime? ProductionDateUtc { get; set; }
    public DateTime ExpiryDateUtc { get; set; }
    public string? StorageLocation { get; set; }
    public bool IsActive { get; set; } = true;
    public WarehouseProfile WarehouseProfile { get; set; } = null!;
    public Medicine Medicine { get; set; } = null!;
}

public class PharmacySupplyOrder : BaseEntity
{
    public Guid PharmacyProfileId { get; set; }
    public Guid WarehouseProfileId { get; set; }
    public string OrderCode { get; set; } = string.Empty;
    public string Status { get; set; } = SupplyOrderStatuses.Submitted;
    public string? PharmacyNote { get; set; }
    public string? WarehouseNote { get; set; }
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime? AcceptedAtUtc { get; set; }
    public DateTime? DeliveredAtUtc { get; set; }
    public PharmacyProfile PharmacyProfile { get; set; } = null!;
    public WarehouseProfile WarehouseProfile { get; set; } = null!;
    public ICollection<PharmacySupplyOrderItem> Items { get; set; } = [];
    public DeliveryShipment? Shipment { get; set; }
    public SupplyInvoice? Invoice { get; set; }
}

public class SupplyInvoice : BaseEntity
{
    public Guid PharmacySupplyOrderId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string Status { get; set; } = SupplyInvoiceStatuses.Issued;
    public string PaymentStatus { get; set; } = SupplyPaymentStatuses.Unpaid;
    public string PaymentMethod { get; set; } = SupplyPaymentMethods.CashOnDelivery;
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public DateTime IssuedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime DueAtUtc { get; set; }
    public DateTime? PaidAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public string? WarehouseNote { get; set; }
    public string? PharmacyNote { get; set; }
    public PharmacySupplyOrder PharmacySupplyOrder { get; set; } = null!;
    public ICollection<SupplyPayment> Payments { get; set; } = [];
}

public class SupplyPayment : BaseEntity
{
    public Guid SupplyInvoiceId { get; set; }
    public decimal Amount { get; set; }
    public string Method { get; set; } = SupplyPaymentMethods.CashOnDelivery;
    public string Status { get; set; } = SupplyPaymentStatuses.Paid;
    public string? ReferenceNumber { get; set; }
    public string? Note { get; set; }
    public Guid RecordedByUserId { get; set; }
    public DateTime PaidAtUtc { get; set; } = DateTime.UtcNow;
    public SupplyInvoice SupplyInvoice { get; set; } = null!;
}

public class PharmacySupplyOrderItem : BaseEntity
{
    public Guid PharmacySupplyOrderId { get; set; }
    public Guid MedicineId { get; set; }
    public Guid? MedicineBatchId { get; set; }
    public int RequestedQuantity { get; set; }
    public int ApprovedQuantity { get; set; }
    public int DeliveredQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public PharmacySupplyOrder PharmacySupplyOrder { get; set; } = null!;
    public Medicine Medicine { get; set; } = null!;
    public MedicineBatch? MedicineBatch { get; set; }
    public ICollection<SupplyOrderItemBatchAllocation> BatchAllocations { get; set; } = [];
}

public class SupplyOrderItemBatchAllocation : BaseEntity
{
    public Guid PharmacySupplyOrderItemId { get; set; }
    public Guid MedicineBatchId { get; set; }
    public int ReservedQuantity { get; set; }
    public int DeliveredQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public PharmacySupplyOrderItem PharmacySupplyOrderItem { get; set; } = null!;
    public MedicineBatch MedicineBatch { get; set; } = null!;
    public ICollection<SupplyReturnBatchAllocation> ReturnAllocations { get; set; } = [];
    public PharmacyInventoryBatch? PharmacyInventoryBatch { get; set; }
}

public class PharmacyInventoryBatch : BaseEntity
{
    public Guid PharmacyProfileId { get; set; }
    public Guid MedicineId { get; set; }
    public Guid SupplyOrderItemBatchAllocationId { get; set; }
    public string BatchNumber { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public DateTime ExpiryDateUtc { get; set; }
    public DateTime ReceivedAtUtc { get; set; } = DateTime.UtcNow;
    public PharmacyProfile PharmacyProfile { get; set; } = null!;
    public Medicine Medicine { get; set; } = null!;
    public SupplyOrderItemBatchAllocation SupplyOrderItemBatchAllocation { get; set; } = null!;
}

public class DeliveryShipment : BaseEntity
{
    public Guid PharmacySupplyOrderId { get; set; }
    public Guid? RepresentativeProfileId { get; set; }
    public string ShipmentCode { get; set; } = string.Empty;
    public string PickupQrToken { get; set; } = string.Empty;
    public string Status { get; set; } = ShipmentStatuses.Created;
    public int PackageCount { get; set; }
    public DateTime? DispatchedAtUtc { get; set; }
    public DateTime? DeliveredAtUtc { get; set; }
    public string? DeliveryProofNote { get; set; }
    public PharmacySupplyOrder PharmacySupplyOrder { get; set; } = null!;
    public WarehouseRepresentativeProfile? RepresentativeProfile { get; set; }
    public ICollection<DeliveryTrackingEvent> TrackingEvents { get; set; } = [];
}

public class DeliveryTrackingEvent : BaseEntity
{
    public Guid DeliveryShipmentId { get; set; }
    public Guid ChangedByUserId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Note { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public DeliveryShipment DeliveryShipment { get; set; } = null!;
}

public class SupplyReturn : BaseEntity
{
    public Guid PharmacySupplyOrderId { get; set; }
    public Guid PharmacySupplyOrderItemId { get; set; }
    public int Quantity { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = SupplyReturnStatuses.Requested;
    public string? ReviewNote { get; set; }
    public PharmacySupplyOrder PharmacySupplyOrder { get; set; } = null!;
    public PharmacySupplyOrderItem PharmacySupplyOrderItem { get; set; } = null!;
    public ICollection<SupplyReturnBatchAllocation> BatchAllocations { get; set; } = [];
}

public class SupplyReturnBatchAllocation : BaseEntity
{
    public Guid SupplyReturnId { get; set; }
    public Guid SupplyOrderItemBatchAllocationId { get; set; }
    public int Quantity { get; set; }
    public SupplyReturn SupplyReturn { get; set; } = null!;
    public SupplyOrderItemBatchAllocation SupplyOrderItemBatchAllocation { get; set; } = null!;
}

public class MedicineRecall : BaseEntity
{
    public Guid WarehouseProfileId { get; set; }
    public Guid MedicineBatchId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Severity { get; set; } = "High";
    public string Status { get; set; } = MedicineRecallStatuses.Active;
    public DateTime InitiatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
    public WarehouseProfile WarehouseProfile { get; set; } = null!;
    public MedicineBatch MedicineBatch { get; set; } = null!;
}
