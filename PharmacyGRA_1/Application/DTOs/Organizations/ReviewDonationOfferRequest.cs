namespace PharmacyProjectGRA.Application.DTOs.Organizations;

public class ReviewDonationOfferRequest
{
    public string Status { get; set; } = string.Empty;
    public string? ReviewNote { get; set; }
}
