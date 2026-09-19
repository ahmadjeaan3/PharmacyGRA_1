namespace PharmacyProjectGRA.Application.DTOs.Sos;

public sealed class CreateUrgentMedicineRequest
{
    public string MedicineName { get; set; } = string.Empty;
    public string? Message { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public double? AccuracyMeters { get; set; }
    public bool ShareContactAndLocation { get; set; }
}

public sealed class CreateGuestUrgentMedicineRequest
{
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string MedicineName { get; set; } = string.Empty;
    public string Area { get; set; } = string.Empty;
    public string? Message { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public double? AccuracyMeters { get; set; }
    public bool ShareContactAndLocation { get; set; }
    public string? Website { get; set; }
}

public sealed class UpdateUrgentMedicineStatus
{
    public string Status { get; set; } = string.Empty;
    public string? Note { get; set; }
}

public sealed class UrgentMedicineRequestDto
{
    public Guid Id { get; init; }
    public string MedicineName { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
    public double? Latitude { get; init; }
    public double? Longitude { get; init; }
    public double? AccuracyMeters { get; init; }
    public string Status { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? UpdatedAtUtc { get; init; }
    public string? HandledByName { get; init; }
    public string? ResolutionNote { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string? PhoneNumber { get; init; }
    public string? Area { get; init; }
    public bool IsGuest { get; init; }
    public string? PublicReferenceCode { get; init; }
}

public sealed class UrgentMedicineCreateResultDto
{
    public UrgentMedicineRequestDto Request { get; init; } = null!;
    public int RecipientCount { get; init; }
    public double RadiusKm { get; init; }
}

public sealed class GuestUrgentMedicineCreateResultDto
{
    public string ReferenceCode { get; init; } = string.Empty;
    public string TrackingToken { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public int RecipientCount { get; init; }
    public double? RadiusKm { get; init; }
}

public sealed class GuestUrgentMedicineTrackingDto
{
    public string? PublicReferenceCode { get; init; }
    public string MedicineName { get; init; } = string.Empty;
    public string? GuestArea { get; init; }
    public string Status { get; init; } = string.Empty;
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? UpdatedAtUtc { get; init; }
    public string? HandledByName { get; init; }
    public string? ResolutionNote { get; init; }
}
