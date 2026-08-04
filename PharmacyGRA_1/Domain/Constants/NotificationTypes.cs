namespace PharmacyProjectGRA.Domain.Constants;

public static class NotificationTypes
{
    public const string MedicineRequestCreated = "MedicineRequestCreated";
    public const string MedicineRequestStatusUpdated = "MedicineRequestStatusUpdated";
    public const string MedicineRequestCancelled = "MedicineRequestCancelled";
    public const string PharmacyApprovalUpdated = "PharmacyApprovalUpdated";
    public const string PharmacyLicenseVerificationUpdated = "PharmacyLicenseVerificationUpdated";
    public const string OrganizationApprovalUpdated = "OrganizationApprovalUpdated";
    public const string OrganizationVerificationReviewed = "OrganizationVerificationReviewed";
    public const string DonationOfferCreated = "DonationOfferCreated";
    public const string DonationOfferReviewed = "DonationOfferReviewed";
    public const string AssistanceRequestCreated = "AssistanceRequestCreated";
    public const string AssistanceRequestUpdated = "AssistanceRequestUpdated";
    public const string AccountStatusUpdated = "AccountStatusUpdated";
    public static readonly IReadOnlyCollection<string> All =
    [
        MedicineRequestCreated,
        MedicineRequestStatusUpdated,
        MedicineRequestCancelled,
        PharmacyApprovalUpdated,
        PharmacyLicenseVerificationUpdated,
        OrganizationApprovalUpdated,
        OrganizationVerificationReviewed,
        DonationOfferCreated,
        DonationOfferReviewed,
        AssistanceRequestCreated,
        AssistanceRequestUpdated,
        AccountStatusUpdated
    ];
}
