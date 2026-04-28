using System.Globalization;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;
using PharmacyProjectGRA.Application.DTOs.Users;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;

namespace PharmacyProjectGRA.Infrastructure.Services;

internal static class MedicineRequestWorkflowService
{
    public static string GenerateRequestCode() =>
        $"MR-{DateTime.UtcNow:yyyyMMddHHmmss}-{Random.Shared.Next(1000, 9999).ToString(CultureInfo.InvariantCulture)}";

    public static void ApplyPharmacyStatusUpdate(MedicineRequest request, string requestedStatus, string? responseNote, DateTime utcNow)
    {
        var nextStatus = MedicineRequestWorkflow.Normalize(requestedStatus);
        var currentStatus = MedicineRequestWorkflow.Normalize(request.Status);
        var normalizedNote = string.IsNullOrWhiteSpace(responseNote) ? null : responseNote.Trim();

        if (!MedicineRequestWorkflow.CanTransition(currentStatus, nextStatus))
        {
            var allowed = MedicineRequestWorkflow.GetAllowedNextStatuses(currentStatus);
            var allowedText = allowed.Count == 0 ? "no further transitions" : string.Join(", ", allowed);
            throw new InvalidOperationException($"Cannot change request status from {currentStatus} to {nextStatus}. Allowed next statuses: {allowedText}.");
        }

        request.Status = nextStatus;
        request.PharmacyResponseNote = normalizedNote;
        request.StatusUpdatedAtUtc = utcNow;

        if (request.RespondedAtUtc is null && nextStatus is not MedicineRequestStatuses.Pending and not MedicineRequestStatuses.Cancelled)
        {
            request.RespondedAtUtc = utcNow;
        }

        if (nextStatus is MedicineRequestStatuses.Seen or MedicineRequestStatuses.Accepted or MedicineRequestStatuses.ReadyForPickup or MedicineRequestStatuses.Fulfilled or MedicineRequestStatuses.Rejected)
        {
            request.SeenAtUtc ??= utcNow;
        }

        if (nextStatus is MedicineRequestStatuses.Accepted or MedicineRequestStatuses.ReadyForPickup or MedicineRequestStatuses.Fulfilled)
        {
            request.AcceptedAtUtc ??= utcNow;
        }

        if (nextStatus is MedicineRequestStatuses.ReadyForPickup or MedicineRequestStatuses.Fulfilled)
        {
            request.ReadyForPickupAtUtc ??= utcNow;
        }

        request.FulfilledAtUtc = nextStatus == MedicineRequestStatuses.Fulfilled
            ? utcNow
            : request.FulfilledAtUtc;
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
            CanCancel = MedicineRequestWorkflow.CanUserCancel(request.Status),
            IsFinalStatus = MedicineRequestWorkflow.IsFinalStatus(request.Status),
            CreatedAtUtc = request.CreatedAtUtc,
            StatusUpdatedAtUtc = request.StatusUpdatedAtUtc,
            RespondedAtUtc = request.RespondedAtUtc,
            SeenAtUtc = request.SeenAtUtc,
            AcceptedAtUtc = request.AcceptedAtUtc,
            ReadyForPickupAtUtc = request.ReadyForPickupAtUtc,
            FulfilledAtUtc = request.FulfilledAtUtc,
            CancelledAtUtc = request.CancelledAtUtc,
            PharmacyPhoneNumber = request.PharmacyProfile.AppUser?.PhoneNumber,
            PharmacyIsOpenNow = status.IsOpenNow,
            PharmacyStatusText = status.StatusText
        };
    }

    public static UserMedicineRequestDetailsDto MapUserDetails(MedicineRequest request, InventoryItem? inventoryItem, string? pharmacyGoogleMapsUrl)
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
            CanCancel = summary.CanCancel,
            IsFinalStatus = summary.IsFinalStatus,
            CreatedAtUtc = summary.CreatedAtUtc,
            StatusUpdatedAtUtc = summary.StatusUpdatedAtUtc,
            RespondedAtUtc = summary.RespondedAtUtc,
            SeenAtUtc = summary.SeenAtUtc,
            AcceptedAtUtc = summary.AcceptedAtUtc,
            ReadyForPickupAtUtc = summary.ReadyForPickupAtUtc,
            FulfilledAtUtc = summary.FulfilledAtUtc,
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
            IsMedicineCurrentlyAvailable = inventoryItem is not null && inventoryItem.IsAvailable && inventoryItem.Quantity > 0,
            CurrentInventoryQuantity = inventoryItem?.Quantity ?? 0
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
            IsFinalStatus = MedicineRequestWorkflow.IsFinalStatus(request.Status),
            CreatedAtUtc = request.CreatedAtUtc,
            StatusUpdatedAtUtc = request.StatusUpdatedAtUtc,
            RespondedAtUtc = request.RespondedAtUtc,
            SeenAtUtc = request.SeenAtUtc,
            AcceptedAtUtc = request.AcceptedAtUtc,
            ReadyForPickupAtUtc = request.ReadyForPickupAtUtc,
            FulfilledAtUtc = request.FulfilledAtUtc,
            CancelledAtUtc = request.CancelledAtUtc
        };

    public static PharmacyRequestDetailsDto MapPharmacyDetails(MedicineRequest request, InventoryItem? inventoryItem)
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
            IsFinalStatus = summary.IsFinalStatus,
            CreatedAtUtc = summary.CreatedAtUtc,
            StatusUpdatedAtUtc = summary.StatusUpdatedAtUtc,
            RespondedAtUtc = summary.RespondedAtUtc,
            SeenAtUtc = summary.SeenAtUtc,
            AcceptedAtUtc = summary.AcceptedAtUtc,
            ReadyForPickupAtUtc = summary.ReadyForPickupAtUtc,
            FulfilledAtUtc = summary.FulfilledAtUtc,
            CancelledAtUtc = summary.CancelledAtUtc,
            PharmacyName = request.PharmacyProfile.PharmacyName,
            UserEmail = request.User.Email ?? string.Empty,
            PharmacyResponseNote = request.PharmacyResponseNote,
            IsMedicineCurrentlyAvailable = inventoryItem is not null && inventoryItem.IsAvailable && inventoryItem.Quantity > 0,
            CurrentInventoryQuantity = inventoryItem?.Quantity ?? 0,
            AllowedNextStatuses = MedicineRequestWorkflow.GetAllowedNextStatuses(request.Status)
        };
    }

    public static string BuildNotificationTitle(string status) =>
        MedicineRequestWorkflow.Normalize(status) switch
        {
            MedicineRequestStatuses.Pending => "Medicine request pending",
            MedicineRequestStatuses.Seen => "Medicine request seen",
            MedicineRequestStatuses.Accepted => "Medicine request accepted",
            MedicineRequestStatuses.ReadyForPickup => "Medicine request ready for pickup",
            MedicineRequestStatuses.Rejected => "Medicine request rejected",
            MedicineRequestStatuses.Fulfilled => "Medicine request completed",
            MedicineRequestStatuses.Cancelled => "Medicine request cancelled",
            _ => "Medicine request updated"
        };

    public static string BuildNotificationMessage(string pharmacyName, string medicineName, string status, string? pharmacyResponseNote)
    {
        var displayStatus = MedicineRequestWorkflow.GetDisplayText(status);
        var message = $"{pharmacyName} updated your request for {medicineName} to {displayStatus}.";
        return string.IsNullOrWhiteSpace(pharmacyResponseNote)
            ? message
            : $"{message} Note: {pharmacyResponseNote.Trim()}";
    }
}
