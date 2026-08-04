namespace PharmacyProjectGRA.Application.DTOs.Medicines;

public sealed class MedicineAliasDto
{
    public Guid Id { get; set; }
    public string Value { get; set; } = string.Empty;
    public string Language { get; set; } = string.Empty;
    public string AliasType { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public bool IsVerified { get; set; }
}

public sealed class MedicineAliasInputDto
{
    public string Value { get; set; } = string.Empty;
    public string Language { get; set; } = "ar";
    public string AliasType { get; set; } = "Common";
}

