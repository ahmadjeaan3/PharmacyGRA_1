namespace PharmacyProjectGRA.Infrastructure.Options;

public class AdminAccountOptions
{
    public const string SectionName = "AdminAccount";

    public bool Enabled { get; set; } = true;
    public string FullName { get; set; } = "System Administrator";
    public string Email { get; set; } = "admin@pharmacy.local";
    public string Password { get; set; } = "Admin@12345";
    public string PhoneNumber { get; set; } = "0999999999";
}
