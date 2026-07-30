namespace PharmacyProjectGRA.Domain.Constants;

public static class ApplicationRoles
{
    public const string Admin = "Admin";
    public const string Pharmacy = "Pharmacy";
    public const string Organization = "Organization";
    public const string User = "User";
    public const string Warehouse = "Warehouse";
    public const string Representative = "Representative";
    public static readonly string[] All = [Admin, Pharmacy, Organization, User, Warehouse, Representative];
}
