namespace PharmacyProjectGRA.Application.DTOs.Medicines;

public sealed class UpdateMedicineLocalizationRequest
{
    public string? ArabicName { get; set; }
    public string? ArabicScientificName { get; set; }
    public IReadOnlyList<MedicineAliasInputDto> Aliases { get; set; } = [];
}

