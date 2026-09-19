namespace PharmacyProjectGRA.Infrastructure.Options;

public class AdminAccountOptions
{
    public const string SectionName = "AdminAccount";

    public bool Enabled { get; set; }
    public string FullName { get; set; } = "وزارة الصحة - مركز الرصد الدوائي";
    public string Email { get; set; } = "admin@pharmacy.local";
    public string Password { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = "0999999999";
}
