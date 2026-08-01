namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class AddPharmacyInventoryBatchRequest
{
    public List<UpsertPharmacyInventoryRequest> Items { get; set; } = [];
}
