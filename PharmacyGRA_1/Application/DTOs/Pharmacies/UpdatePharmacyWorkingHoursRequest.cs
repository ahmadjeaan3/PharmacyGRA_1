namespace PharmacyProjectGRA.Application.DTOs.Pharmacies;

public class UpdatePharmacyWorkingHoursRequest
{
    public IReadOnlyList<PharmacyWorkingPeriodRequest> Periods { get; set; } = [];
}
