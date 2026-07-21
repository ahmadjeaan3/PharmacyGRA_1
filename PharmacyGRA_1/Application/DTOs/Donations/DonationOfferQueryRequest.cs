namespace PharmacyProjectGRA.Application.DTOs.Donations;

public class DonationOfferQueryRequest
{
    public string? Status { get; set; }
    public int Take { get; set; } = 50;
}
