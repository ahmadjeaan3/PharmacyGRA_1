namespace PharmacyProjectGRA.Application.DTOs.Account;

public class UpdateAccountProfileRequest
{
    public string FullName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
}
