using PharmacyProjectGRA.Application.DTOs.Donations;

namespace PharmacyProjectGRA.Application.Abstractions.Donations;

public interface IDonationNetworkService
{
    Task<DonationOfferDto> CreateDonationOfferAsync(Guid userId, CreateMedicineDonationOfferRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DonationOfferDto>> GetMyDonationOffersAsync(Guid userId, DonationOfferQueryRequest request, CancellationToken cancellationToken = default);
    Task<MedicineAssistanceRequestDto> CreateAssistanceRequestAsync(Guid userId, CreateMedicineAssistanceRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MedicineAssistanceRequestDto>> GetMyAssistanceRequestsAsync(Guid userId, MedicineAssistanceRequestQueryRequest request, CancellationToken cancellationToken = default);
}
