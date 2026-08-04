namespace PharmacyProjectGRA.Domain.Constants;

public static class MedicineAliasLanguages
{
    public const string Arabic = "ar";
    public const string English = "en";
    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        Arabic,
        English
    };
}

public static class MedicineAliasTypes
{
    public const string TradeName = "TradeName";
    public const string ScientificName = "ScientificName";
    public const string Common = "Common";
    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        TradeName,
        ScientificName,
        Common
    };
}

public static class MedicineAliasSources
{
    public const string Admin = "Admin";
    public const string OfficialCatalog = "OfficialCatalog";
}

