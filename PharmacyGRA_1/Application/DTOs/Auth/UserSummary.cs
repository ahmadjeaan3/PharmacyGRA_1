namespace PharmacyProjectGRA.Application.DTOs.Auth;

public class UserSummary
{
    public Guid UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public IReadOnlyList<string> Roles { get; set; } = [];
    public Guid? PharmacyProfileId { get; set; }
    public Guid? OrganizationProfileId { get; set; }
    public bool HasProfileImage { get; set; }
    public DateTime? ProfileImageUpdatedAtUtc { get; set; }
}
