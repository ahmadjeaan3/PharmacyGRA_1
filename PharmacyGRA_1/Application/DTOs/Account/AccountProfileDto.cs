namespace PharmacyProjectGRA.Application.DTOs.Account;

public class AccountProfileDto
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = [];
    public bool IsActive { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public bool HasProfileImage { get; set; }
    public DateTime? ProfileImageUpdatedAtUtc { get; set; }
}
