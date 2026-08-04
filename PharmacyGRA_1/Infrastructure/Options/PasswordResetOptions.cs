namespace PharmacyProjectGRA.Infrastructure.Options;

public sealed class PasswordResetOptions
{
    public const string SectionName = "PasswordReset";

    public bool SmtpEnabled { get; set; }
    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromEmail { get; set; } = string.Empty;
    public string FromName { get; set; } = "دوائي";
    public bool ExposeTokenInDevelopment { get; set; }
}
