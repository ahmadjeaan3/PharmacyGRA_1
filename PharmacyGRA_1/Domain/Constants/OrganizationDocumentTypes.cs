namespace PharmacyProjectGRA.Domain.Constants;

public static class OrganizationDocumentTypes
{
    public const string RegistrationCertificate = "RegistrationCertificate";
    public const string OperatingLicense = "OperatingLicense";
    public const string ManagerIdentityDocument = "ManagerIdentityDocument";
    public const string TaxOrLegalDocument = "TaxOrLegalDocument";
    public const string Other = "Other";

    public static readonly IReadOnlyCollection<string> All =
    [
        RegistrationCertificate,
        OperatingLicense,
        ManagerIdentityDocument,
        TaxOrLegalDocument,
        Other
    ];
}
