using PharmacyProjectGRA.Domain.Common;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Domain.Entities;

public class MedicineAlias : BaseEntity
{
    public Guid MedicineId { get; set; }
    public Medicine Medicine { get; set; } = null!;
    public string Value { get; set; } = string.Empty;
    public string NormalizedValue { get; set; } = string.Empty;
    public string Language { get; set; } = MedicineAliasLanguages.Arabic;
    public string AliasType { get; set; } = MedicineAliasTypes.Common;
    public string Source { get; set; } = MedicineAliasSources.Admin;
    public bool IsVerified { get; set; }
}
