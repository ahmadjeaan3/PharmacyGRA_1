using PharmacyProjectGRA.Application.DTOs.Donations;

namespace PharmacyProjectGRA.Application.Abstractions.Donations;

public interface IDonationNetworkService
{
    Task<IReadOnlyList<DonationVerificationPharmacyDto>> GetVerificationPharmaciesAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<DonationOfferDto> CreateDonationOfferAsync(Guid userId, CreateMedicineDonationOfferRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DonationOfferDto>> GetMyDonationOffersAsync(Guid userId, DonationOfferQueryRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DonationOfferDto>> GetPharmacyDonationOffersAsync(Guid pharmacyUserId, DonationOfferQueryRequest request, CancellationToken cancellationToken = default);
    Task<DonationOfferDto> ReviewDonationOfferByPharmacyAsync(Guid pharmacyUserId, Guid offerId, PharmacyDonationReviewRequest request, CancellationToken cancellationToken = default);
    Task<MedicineAssistanceRequestDto> CreateAssistanceRequestAsync(Guid userId, CreateMedicineAssistanceRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MedicineAssistanceRequestDto>> GetMyAssistanceRequestsAsync(Guid userId, MedicineAssistanceRequestQueryRequest request, CancellationToken cancellationToken = default);
}
