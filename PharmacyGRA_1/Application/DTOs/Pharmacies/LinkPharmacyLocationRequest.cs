namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class LinkPharmacyLocationRequest
{
    public string PlaceId { get; set; } = string.Empty;
    public bool OverwriteName { get; set; }
    public bool OverwriteAddress { get; set; } = true;
}
