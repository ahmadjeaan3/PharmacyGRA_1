namespace PharmacyProjectGRA.Domain.Constants;

public static class ChatIntentTypes
{
    public const string Greeting = "Greeting";
    public const string NearestPharmacies = "NearestPharmacies";
    public const string MedicineSearch = "MedicineSearch";
    public const string HealthCard = "HealthCard";
    public const string LocationHelp = "LocationHelp";
    public const string EndSession = "EndSession";
    public const string Unknown = "Unknown";

    public static readonly IReadOnlyCollection<string> All =
    [
        Greeting,
        NearestPharmacies,
        MedicineSearch,
        HealthCard,
        LocationHelp,
        EndSession,
        Unknown
    ];
}
