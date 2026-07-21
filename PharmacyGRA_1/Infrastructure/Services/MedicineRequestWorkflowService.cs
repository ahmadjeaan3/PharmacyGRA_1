using System.Globalization;
using PharmacyProjectGRA.Application.DTOs.Medicines;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;
using PharmacyProjectGRA.Application.DTOs.Users;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;

namespace PharmacyProjectGRA.Infrastructure.Services;

internal static class MedicineRequestWorkflowService
{
    public static string GenerateRequestCode() =>
        $"MR-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(1000, 9999).ToString(CultureInfo.InvariantCulture)}";

    public static void ApplyPharmacyResponse(
        MedicineRequest request,
        string requestedStatus,
        string? responseNote,
        Medicine? suggestedAlternativeMedicine,
        DateTime utcNow)
    {
        if (!MedicineRequestWorkflow.CanPharmacyRespond(request.Status))
        {
            throw new InvalidOperationException("This medicine request has already been answered or cancelled.");
        }

        var responseStatus = MedicineRequestWorkflow.NormalizePharmacyResponse(requestedStatus);
        if (string.IsNullOrWhiteSpace(responseStatus))
        {
            throw new InvalidOperationException("Invalid pharmacy response status.");
        }

        if (responseStatus == MedicineRequestStatuses.Available && suggestedAlternativeMedicine is not null)
        {
            throw new InvalidOperationException("Alternative medicine can only be suggested when the requested medicine is unavailable.");
        }

        request.Status = responseStatus;
        request.PharmacyResponseNote = string.IsNullOrWhiteSpace(responseNote) ? null : responseNote.Trim();
        request.SuggestedAlternativeMedicineId = suggestedAlternativeMedicine?.Id;
        request.StatusUpdatedAtUtc = utcNow;
        request.RespondedAtUtc = utcNow;
    }

    public static void ApplyUserCancellation(MedicineRequest request, DateTime utcNow)
    {
        if (!MedicineRequestWorkflow.CanUserCancel(request.Status))
        {
            throw new InvalidOperationException("This medicine request cannot be cancelled anymore.");
        }

        request.Status = MedicineRequestStatuses.Cancelled;
        request.StatusUpdatedAtUtc = utcNow;
        request.CancelledAtUtc = utcNow;
    }

    public static UserMedicineRequestSummaryDto MapUserSummary(MedicineRequest request)
    {
        var status = PharmacyScheduleHelper.EvaluateOpenStatus(request.PharmacyProfile, DateTimeOffset.UtcNow);
        return new UserMedicineRequestSummaryDto
        {
            RequestId = request.Id,
            RequestCode = request.RequestCode,
            PharmacyId = request.PharmacyProfileId,
            MedicineId = request.MedicineId,
            PharmacyName = request.PharmacyProfile.PharmacyName,
            MedicineName = request.Medicine.Name,
            RequestedQuantity = request.RequestedQuantity,
            Status = request.Status,
            StatusDisplayText = MedicineRequestWorkflow.GetDisplayText(request.Status),
            Note = request.Note,
            PharmacyResponseNote = request.PharmacyResponseNote,
            SuggestedAlternative = MapAlternativeSuggestion(request.SuggestedAlternativeMedicine),
            CanCancel = MedicineRequestWorkflow.CanUserCancel(request.Status),
            HasPharmacyResponse = request.RespondedAtUtc.HasValue,
            IsFinalStatus = MedicineRequestWorkflow.IsFinalStatus(request.Status),
            CreatedAtUtc = request.CreatedAtUtc,
            StatusUpdatedAtUtc = request.StatusUpdatedAtUtc,
            RespondedAtUtc = request.RespondedAtUtc,
            CancelledAtUtc = request.CancelledAtUtc,
            PharmacyPhoneNumber = request.PharmacyProfile.AppUser?.PhoneNumber,
            PharmacyIsOpenNow = status.IsOpenNow,
            PharmacyStatusText = status.StatusText
        };
    }

    public static UserMedicineRequestDetailsDto MapUserDetails(
        MedicineRequest request,
        InventoryItem? inventoryItem,
        string? pharmacyGoogleMapsUrl)
    {
        var summary = MapUserSummary(request);
        return new UserMedicineRequestDetailsDto
        {
            RequestId = summary.RequestId,
            RequestCode = summary.RequestCode,
            PharmacyId = summary.PharmacyId,
            MedicineId = summary.MedicineId,
            PharmacyName = summary.PharmacyName,
            MedicineName = summary.MedicineName,
            RequestedQuantity = summary.RequestedQuantity,
            Status = summary.Status,
            StatusDisplayText = summary.StatusDisplayText,
            Note = summary.Note,
            PharmacyResponseNote = summary.PharmacyResponseNote,
            SuggestedAlternative = summary.SuggestedAlternative,
            CanCancel = summary.CanCancel,
            HasPharmacyResponse = summary.HasPharmacyResponse,
            IsFinalStatus = summary.IsFinalStatus,
            CreatedAtUtc = summary.CreatedAtUtc,
            StatusUpdatedAtUtc = summary.StatusUpdatedAtUtc,
            RespondedAtUtc = summary.RespondedAtUtc,
            CancelledAtUtc = summary.CancelledAtUtc,
            PharmacyPhoneNumber = summary.PharmacyPhoneNumber,
            PharmacyIsOpenNow = summary.PharmacyIsOpenNow,
            PharmacyStatusText = summary.PharmacyStatusText,
            PharmacyCity = request.PharmacyProfile.City,
            PharmacyArea = request.PharmacyProfile.Area,
            PharmacyAddress = request.PharmacyProfile.Address,
            PharmacyLatitude = request.PharmacyProfile.Latitude,
            PharmacyLongitude = request.PharmacyProfile.Longitude,
            PharmacyGoogleMapsUrl = pharmacyGoogleMapsUrl,
            IsRequestedMedicineCurrentlyAvailable = inventoryItem is not null && inventoryItem.IsAvailable && inventoryItem.Quantity > 0
        };
    }

    public static PharmacyRequestSummaryDto MapPharmacySummary(MedicineRequest request) =>
        new()
        {
            RequestId = request.Id,
            RequestCode = request.RequestCode,
            PharmacyId = request.PharmacyProfileId,
            UserId = request.UserId,
            MedicineId = request.MedicineId,
            MedicineName = request.Medicine.Name,
            UserFullName = request.User.FullName,
            UserPhoneNumber = request.User.PhoneNumber,
            RequestedQuantity = request.RequestedQuantity,
            Status = request.Status,
            StatusDisplayText = MedicineRequestWorkflow.GetDisplayText(request.Status),
            Note = request.Note,
            PharmacyResponseNote = request.PharmacyResponseNote,
            SuggestedAlternative = MapAlternativeSuggestion(request.SuggestedAlternativeMedicine),
            CanRespond = MedicineRequestWorkflow.CanPharmacyRespond(request.Status),
            HasPharmacyResponse = request.RespondedAtUtc.HasValue,
            IsFinalStatus = MedicineRequestWorkflow.IsFinalStatus(request.Status),
            CreatedAtUtc = request.CreatedAtUtc,
            StatusUpdatedAtUtc = request.StatusUpdatedAtUtc,
            RespondedAtUtc = request.RespondedAtUtc,
            CancelledAtUtc = request.CancelledAtUtc
        };

    public static PharmacyRequestDetailsDto MapPharmacyDetails(
        MedicineRequest request,
        InventoryItem? inventoryItem,
        IReadOnlyList<MedicineAlternativeSuggestionDto> alternativeCandidates)
    {
        var summary = MapPharmacySummary(request);
        return new PharmacyRequestDetailsDto
        {
            RequestId = summary.RequestId,
            RequestCode = summary.RequestCode,
            PharmacyId = summary.PharmacyId,
            UserId = summary.UserId,
            MedicineId = summary.MedicineId,
            MedicineName = summary.MedicineName,
            UserFullName = summary.UserFullName,
            UserPhoneNumber = summary.UserPhoneNumber,
            RequestedQuantity = summary.RequestedQuantity,
            Status = summary.Status,
            StatusDisplayText = summary.StatusDisplayText,
            Note = summary.Note,
            PharmacyResponseNote = summary.PharmacyResponseNote,
            SuggestedAlternative = summary.SuggestedAlternative,
            CanRespond = summary.CanRespond,
            HasPharmacyResponse = summary.HasPharmacyResponse,
            IsFinalStatus = summary.IsFinalStatus,
            CreatedAtUtc = summary.CreatedAtUtc,
            StatusUpdatedAtUtc = summary.StatusUpdatedAtUtc,
            RespondedAtUtc = summary.RespondedAtUtc,
            CancelledAtUtc = summary.CancelledAtUtc,
            PharmacyName = request.PharmacyProfile.PharmacyName,
            UserEmail = request.User.Email ?? string.Empty,
            RequestedMedicineScientificName = request.Medicine.ScientificName,
            RequestedMedicineComposition = request.Medicine.Composition,
            RequestedMedicineDosageForm = request.Medicine.DosageForm,
            RequestedMedicineCapacity = request.Medicine.Capacity,
            IsRequestedMedicineCurrentlyAvailable = inventoryItem is not null && inventoryItem.IsAvailable && inventoryItem.Quantity > 0,
            AlternativeCandidates = alternativeCandidates
        };
    }

    private static MedicineAlternativeSuggestionDto BuildAlternativeSuggestion(Medicine medicine) =>
        new()
        {
            MedicineId = medicine.Id,
            MedicineName = medicine.Name,
            ScientificName = medicine.ScientificName,
            Composition = medicine.Composition,
            DosageForm = medicine.DosageForm,
            Manufacturer = medicine.Manufacturer,
            Capacity = medicine.Capacity
        };

    public static MedicineAlternativeSuggestionDto? MapAlternativeSuggestion(Medicine? medicine) =>
        medicine is null ? null : BuildAlternativeSuggestion(medicine);

    public static string BuildNotificationTitle(string status) =>
        MedicineRequestWorkflow.Normalize(status) switch
        {
            MedicineRequestStatuses.Pending => "Medicine request pending",
            MedicineRequestStatuses.Available => "Medicine request available",
            MedicineRequestStatuses.Unavailable => "Medicine request unavailable",
            MedicineRequestStatuses.Cancelled => "Medicine request cancelled",
            _ => "Medicine request updated"
        };

    public static string BuildNotificationMessage(
        string pharmacyName,
        string medicineName,
        string status,
        string? pharmacyResponseNote,
        Medicine? suggestedAlternativeMedicine)
    {
        var normalizedStatus = MedicineRequestWorkflow.Normalize(status);
        var message = normalizedStatus switch
        {
            MedicineRequestStatuses.Available => $"{pharmacyName} confirmed that {medicineName} is available.",
            MedicineRequestStatuses.Unavailable when suggestedAlternativeMedicine is not null =>
                $"{pharmacyName} marked {medicineName} as unavailable and suggested {suggestedAlternativeMedicine.Name} as an alternative.",
            MedicineRequestStatuses.Unavailable => $"{pharmacyName} marked {medicineName} as unavailable.",
            MedicineRequestStatuses.Cancelled => $"The request for {medicineName} was cancelled.",
            _ => $"{pharmacyName} updated your request for {medicineName}."
        };

        return string.IsNullOrWhiteSpace(pharmacyResponseNote)
            ? message
            : $"{message} Note: {pharmacyResponseNote.Trim()}";
    }
}
