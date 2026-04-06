using PharmacyProjectGRA.Domain.Common;
using System.ComponentModel.DataAnnotations.Schema;

namespace PharmacyProjectGRA.Domain.Entities;

public class PharmacyProfile : BaseEntity
{
    public Guid AppUserId { get; set; }
    public string PharmacyName { get; set; } = string.Empty;
    public string LicenseNumber { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsApproved { get; set; }

    [NotMapped]
    public string Area { get; set; } = string.Empty;

    [NotMapped]
    public string PhoneNumber { get; set; } = string.Empty;

    public AppUser AppUser { get; set; } = null!;
    public ICollection<InventoryItem> InventoryItems { get; set; } = [];
    public ICollection<WorkingHour> WorkingHours { get; set; } = [];
    public ICollection<Rating> Ratings { get; set; } = [];
}
