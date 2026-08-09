namespace PharmacyProjectGRA.Application.DTOs.Admin;

public sealed class AdminWarehouseDto
{
    public Guid WarehouseId { get; set; }
    public Guid OwnerUserId { get; set; }
    public string WarehouseName { get; set; } = string.Empty;
    public string OwnerFullName { get; set; } = string.Empty;
    public string OwnerEmail { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string LicenseNumber { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public bool IsApproved { get; set; }
    public string VerificationStatus { get; set; } = string.Empty;
    public string? ManualReviewNote { get; set; }
    public DateTime? ManuallyReviewedAtUtc { get; set; }
    public bool IsAccountActive { get; set; }
    public decimal MinimumOrderAmount { get; set; }
    public decimal DeliveryFee { get; set; }
    public int MedicineBatchesCount { get; set; }
    public int RepresentativesCount { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public sealed class UpdateWarehouseApprovalRequest
{
    public bool IsApproved { get; set; }
    public bool IsManualDecision { get; set; } = true;
    public string? Reason { get; set; }
}
