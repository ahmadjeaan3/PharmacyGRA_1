using PharmacyProjectGRA.Domain.Common;

namespace PharmacyProjectGRA.Domain.Entities;

public class Prediction : BaseEntity
{
    public Guid UserId { get; set; }
    public string InputText { get; set; } = string.Empty;
    public string OutputText { get; set; } = string.Empty;
    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;

    public AppUser User { get; set; } = null!;
}
