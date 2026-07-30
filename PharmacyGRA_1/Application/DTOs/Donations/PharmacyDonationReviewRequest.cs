namespace PharmacyProjectGRA.Application.DTOs.Donations;

public class PharmacyDonationReviewRequest
{
    public string Status { get; set; } = string.Empty;
    public string? ReviewNote { get; set; }
}
