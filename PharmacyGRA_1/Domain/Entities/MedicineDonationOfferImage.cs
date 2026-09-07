namespace PharmacyProjectGRA.Domain.Entities;

public class MedicineDonationOfferImage
{
    public Guid MedicineDonationOfferId { get; set; }
    public byte[] Data { get; set; } = [];
    public string ContentType { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public MedicineDonationOffer MedicineDonationOffer { get; set; } = null!;
}
