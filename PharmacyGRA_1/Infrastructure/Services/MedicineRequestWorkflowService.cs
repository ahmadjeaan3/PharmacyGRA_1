using System.Globalization;
using System.Text.Json;
using PharmacyProjectGRA.Application.DTOs.Medicines;
using PharmacyProjectGRA.Application.DTOs.Pharmacies;
using PharmacyProjectGRA.Application.DTOs.Users;
using PharmacyProjectGRA.Domain.Constants;
using PharmacyProjectGRA.Domain.Entities;
using PharmacyProjectGRA.Domain.Services;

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
            throw new InvalidOperationException(
                "This medicine request has already been answered or cancelled.");
        }

        var responseStatus =
            MedicineRequestWorkflow.NormalizePharmacyResponse(requestedStatus);

        if (string.IsNullOrWhiteSpace(responseStatus))
        {
            throw new InvalidOperationException(
                "Invalid pharmacy response status.");
        }

        if (responseStatus == MedicineRequestStatuses.Available &&
            suggestedAlternativeMedicine is not null)
        {
            throw new InvalidOperationException(
                "Alternative medicine can only be suggested when the requested medicine is unavailable.");
        }

        request.Status = responseStatus;
        request.PharmacyResponseNote =
            string.IsNullOrWhiteSpace(responseNote)
                ? null
                : responseNote.Trim();

        request.SuggestedAlternativeMedicineId =
            suggestedAlternativeMedicine?.Id;

        request.StatusUpdatedAtUtc = utcNow;
        request.RespondedAtUtc = utcNow;
    }

    public static void ApplyUserCancellation(
        MedicineRequest request,
        DateTime utcNow)
    {
        if (!MedicineRequestWorkflow.CanUserCancel(request.Status))
        {
            throw new InvalidOperationException(
                "This medicine request cannot be cancelled anymore.");
        }

        request.Status = MedicineRequestStatuses.Cancelled;
        request.StatusUpdatedAtUtc = utcNow;
        request.CancelledAtUtc = utcNow;
    }

    public static UserMedicineRequestSummaryDto MapUserSummary(
        MedicineRequest request)
    {
        var status =
            PharmacyScheduleHelper.EvaluateOpenStatus(
                request.PharmacyProfile,
                DateTimeOffset.UtcNow);

        return new UserMedicineRequestSummaryDto
        {
            RequestId = request.Id,
            RequestCode = request.RequestCode,

            PharmacyId = request.PharmacyProfileId,
            MedicineId = request.MedicineId,

            PharmacyName =
                request.PharmacyProfile.PharmacyName,

            MedicineName =
                request.Medicine.Name,

            ArabicMedicineName =
                request.Medicine.ArabicName,

            MedicineDisplayName =
                request.Medicine.ArabicName ??
                request.Medicine.Name,

            // صورة الدواء
            ImageUrl =
                request.Medicine.ImageUrl,

            RequestedQuantity =
                request.RequestedQuantity,

            Status =
                request.Status,

            StatusDisplayText =
                MedicineRequestWorkflow.GetDisplayText(
                    request.Status),

            Note =
                request.Note,

            PharmacyResponseNote =
                request.PharmacyResponseNote,

            SuggestedAlternative =
                MapAlternativeSuggestion(
                    request.SuggestedAlternativeMedicine),

            CanCancel =
                MedicineRequestWorkflow.CanUserCancel(
                    request.Status),

            HasPharmacyResponse =
                request.RespondedAtUtc.HasValue,

            IsFinalStatus =
                MedicineRequestWorkflow.IsFinalStatus(
                    request.Status),

            CreatedAtUtc =
                request.CreatedAtUtc,

            StatusUpdatedAtUtc =
                request.StatusUpdatedAtUtc,

            RespondedAtUtc =
                request.RespondedAtUtc,

            CancelledAtUtc =
                request.CancelledAtUtc,

            PharmacyPhoneNumber =
                request.PharmacyProfile.AppUser?.PhoneNumber,

            PharmacyIsOpenNow =
                status.IsOpenNow,

            PharmacyStatusText =
                status.StatusText
        };
    }

    public static UserMedicineRequestDetailsDto MapUserDetails(
        MedicineRequest request,
        InventoryItem? inventoryItem,
        string? pharmacyGoogleMapsUrl)
    {
        var summary =
            MapUserSummary(request);

        return new UserMedicineRequestDetailsDto
        {
            RequestId =
                summary.RequestId,

            RequestCode =
                summary.RequestCode,

            PharmacyId =
                summary.PharmacyId,

            MedicineId =
                summary.MedicineId,

            PharmacyName =
                summary.PharmacyName,

            MedicineName =
                summary.MedicineName,

            ArabicMedicineName =
                summary.ArabicMedicineName,

            MedicineDisplayName =
                summary.MedicineDisplayName,

            // صورة الدواء
            ImageUrl =
                summary.ImageUrl,

            RequestedQuantity =
                summary.RequestedQuantity,

            Status =
                summary.Status,

            StatusDisplayText =
                summary.StatusDisplayText,

            Note =
                summary.Note,

            PharmacyResponseNote =
                summary.PharmacyResponseNote,

            SuggestedAlternative =
                summary.SuggestedAlternative,

            CanCancel =
                summary.CanCancel,

            HasPharmacyResponse =
                summary.HasPharmacyResponse,

            IsFinalStatus =
                summary.IsFinalStatus,

            CreatedAtUtc =
                summary.CreatedAtUtc,

            StatusUpdatedAtUtc =
                summary.StatusUpdatedAtUtc,

            RespondedAtUtc =
                summary.RespondedAtUtc,

            CancelledAtUtc =
                summary.CancelledAtUtc,

            ShareMedicalProfileWithPharmacy =
                request.ShareMedicalProfileWithPharmacy,

            PharmacyPhoneNumber =
                summary.PharmacyPhoneNumber,

            PharmacyIsOpenNow =
                summary.PharmacyIsOpenNow,

            PharmacyStatusText =
                summary.PharmacyStatusText,

            PharmacyCity =
                request.PharmacyProfile.City,

            PharmacyArea =
                request.PharmacyProfile.Area,

            PharmacyAddress =
                request.PharmacyProfile.Address,

            PharmacyLatitude =
                request.PharmacyProfile.Latitude,

            PharmacyLongitude =
                request.PharmacyProfile.Longitude,

            PharmacyGoogleMapsUrl =
                pharmacyGoogleMapsUrl,

            IsRequestedMedicineCurrentlyAvailable =
                inventoryItem is not null &&
                InventoryAvailabilityRules.IsSellable(
                    inventoryItem,
                    DateTime.UtcNow)
        };
    }

    public static PharmacyRequestSummaryDto MapPharmacySummary(
        MedicineRequest request) =>
        new()
        {
            RequestId =
                request.Id,

            RequestCode =
                request.RequestCode,

            PharmacyId =
                request.PharmacyProfileId,

            UserId =
                request.UserId,

            MedicineId =
                request.MedicineId,

            MedicineName =
                request.Medicine.Name,

            ArabicMedicineName =
                request.Medicine.ArabicName,

            MedicineDisplayName =
                request.Medicine.ArabicName ??
                request.Medicine.Name,

            UserFullName =
                request.User.FullName,

            UserPhoneNumber =
                request.User.PhoneNumber,

            RequestedQuantity =
                request.RequestedQuantity,

            Status =
                request.Status,

            StatusDisplayText =
                MedicineRequestWorkflow.GetDisplayText(
                    request.Status),

            Note =
                request.Note,

            PharmacyResponseNote =
                request.PharmacyResponseNote,

            SuggestedAlternative =
                MapAlternativeSuggestion(
                    request.SuggestedAlternativeMedicine),

            CanRespond =
                MedicineRequestWorkflow.CanPharmacyRespond(
                    request.Status),

            HasPharmacyResponse =
                request.RespondedAtUtc.HasValue,

            IsFinalStatus =
                MedicineRequestWorkflow.IsFinalStatus(
                    request.Status),

            CreatedAtUtc =
                request.CreatedAtUtc,

            StatusUpdatedAtUtc =
                request.StatusUpdatedAtUtc,

            RespondedAtUtc =
                request.RespondedAtUtc,

            CancelledAtUtc =
                request.CancelledAtUtc
        };

    public static PharmacyRequestDetailsDto MapPharmacyDetails(
        MedicineRequest request,
        InventoryItem? inventoryItem,
        IReadOnlyList<MedicineAlternativeSuggestionDto> alternativeCandidates)
    {
        var summary =
            MapPharmacySummary(request);

        return new PharmacyRequestDetailsDto
        {
            RequestId =
                summary.RequestId,

            RequestCode =
                summary.RequestCode,

            PharmacyId =
                summary.PharmacyId,

            UserId =
                summary.UserId,

            MedicineId =
                summary.MedicineId,

            MedicineName =
                summary.MedicineName,

            ArabicMedicineName =
                summary.ArabicMedicineName,

            MedicineDisplayName =
                summary.MedicineDisplayName,

            UserFullName =
                summary.UserFullName,

            UserPhoneNumber =
                summary.UserPhoneNumber,

            RequestedQuantity =
                summary.RequestedQuantity,

            Status =
                summary.Status,

            StatusDisplayText =
                summary.StatusDisplayText,

            Note =
                summary.Note,

            PharmacyResponseNote =
                summary.PharmacyResponseNote,

            SuggestedAlternative =
                summary.SuggestedAlternative,

            CanRespond =
                summary.CanRespond,

            HasPharmacyResponse =
                summary.HasPharmacyResponse,

            IsFinalStatus =
                summary.IsFinalStatus,

            CreatedAtUtc =
                summary.CreatedAtUtc,

            StatusUpdatedAtUtc =
                summary.StatusUpdatedAtUtc,

            RespondedAtUtc =
                summary.RespondedAtUtc,

            CancelledAtUtc =
                summary.CancelledAtUtc,

            MedicalProfileAccessGranted =
                request.ShareMedicalProfileWithPharmacy,

            MedicalProfileSharedAtUtc =
                request.MedicalProfileSharedAtUtc,

            SharedMedicalProfile =
                request.ShareMedicalProfileWithPharmacy
                    ? MapSharedMedicalProfile(request.User.MedicalProfile)
                    : null,

            PharmacyName =
                request.PharmacyProfile.PharmacyName,

            UserEmail =
                request.User.Email ??
                string.Empty,

            RequestedMedicineScientificName =
                request.Medicine.ScientificName,

            RequestedMedicineArabicScientificName =
                request.Medicine.ArabicScientificName,

            RequestedMedicineComposition =
                request.Medicine.Composition,

            RequestedMedicineDosageForm =
                request.Medicine.DosageForm,

            RequestedMedicineCapacity =
                request.Medicine.Capacity,

            IsRequestedMedicineCurrentlyAvailable =
                inventoryItem is not null &&
                InventoryAvailabilityRules.IsSellable(
                    inventoryItem,
                    DateTime.UtcNow),

            AlternativeCandidates =
                alternativeCandidates
        };
    }

    private static SharedPatientMedicalProfileDto MapSharedMedicalProfile(
        UserMedicalProfile? profile)
    {
        var dateOfBirth = profile?.DateOfBirth;
        return new SharedPatientMedicalProfileDto
        {
            HasMedicalProfile = profile is not null,
            DateOfBirth = dateOfBirth,
            Age = dateOfBirth.HasValue ? CalculateAge(dateOfBirth.Value) : null,
            BloodType = profile?.BloodType,
            Allergies = DeserializeMedicalItems(profile?.AllergiesSerialized),
            ChronicConditions = DeserializeMedicalItems(profile?.ChronicConditionsSerialized),
            CurrentMedications = DeserializeMedicalItems(profile?.CurrentMedicationsSerialized),
            LastUpdatedAtUtc = profile?.LastUpdatedAtUtc
        };
    }

    private static int CalculateAge(DateOnly dateOfBirth)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var age = today.Year - dateOfBirth.Year;
        return dateOfBirth > today.AddYears(-age) ? age - 1 : age;
    }

    private static IReadOnlyList<string> DeserializeMedicalItems(string? serialized)
    {
        if (string.IsNullOrWhiteSpace(serialized)) return [];

        try
        {
            return JsonSerializer.Deserialize<List<string>>(serialized) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static MedicineAlternativeSuggestionDto
        BuildAlternativeSuggestion(Medicine medicine) =>
        new()
        {
            MedicineId =
                medicine.Id,

            MedicineName =
                medicine.Name,

            ArabicMedicineName =
                medicine.ArabicName,

            MedicineDisplayName =
                medicine.ArabicName ??
                medicine.Name,

            ScientificName =
                medicine.ScientificName,

            ArabicScientificName =
                medicine.ArabicScientificName,

            Composition =
                medicine.Composition,

            DosageForm =
                medicine.DosageForm,

            Manufacturer =
                medicine.Manufacturer,

            Capacity =
                medicine.Capacity
        };

    public static MedicineAlternativeSuggestionDto?
        MapAlternativeSuggestion(Medicine? medicine) =>
        medicine is null
            ? null
            : BuildAlternativeSuggestion(medicine);

    public static string BuildNotificationTitle(
        string status) =>
        MedicineRequestWorkflow.Normalize(status) switch
        {
            MedicineRequestStatuses.Pending =>
                "طلب الدواء بانتظار المراجعة",

            MedicineRequestStatuses.Available =>
                "الدواء متوفر",

            MedicineRequestStatuses.Unavailable =>
                "الدواء غير متوفر",

            MedicineRequestStatuses.Cancelled =>
                "تم إلغاء طلب الدواء",

            MedicineRequestStatuses.Completed =>
                "تم استلام الدواء",

            _ =>
                "تم تحديث طلب الدواء"
        };

    public static string BuildNotificationMessage(
        string pharmacyName,
        string medicineName,
        string status,
        string? pharmacyResponseNote,
        Medicine? suggestedAlternativeMedicine)
    {
        var normalizedStatus =
            MedicineRequestWorkflow.Normalize(status);

        var message =
            normalizedStatus switch
            {
                MedicineRequestStatuses.Available =>
                    $"أكدت {pharmacyName} توفر دواء {medicineName}.",

                MedicineRequestStatuses.Unavailable
                    when suggestedAlternativeMedicine is not null =>
                    $"أفادت {pharmacyName} بعدم توفر {medicineName} واقترحت {suggestedAlternativeMedicine.ArabicName ?? suggestedAlternativeMedicine.Name} بديلًا عنه.",

                MedicineRequestStatuses.Unavailable =>
                    $"أفادت {pharmacyName} بعدم توفر دواء {medicineName}.",

                MedicineRequestStatuses.Cancelled =>
                    $"تم إلغاء طلب دواء {medicineName}.",

                MedicineRequestStatuses.Completed =>
                    $"تم تأكيد استلام دواء {medicineName} من {pharmacyName}.",

                _ =>
                    $"حدّثت {pharmacyName} حالة طلبك لدواء {medicineName}."
            };

        return string.IsNullOrWhiteSpace(
            pharmacyResponseNote)
            ? message
            : $"{message} ملاحظة الصيدلية: {pharmacyResponseNote.Trim()}";
    }
}
