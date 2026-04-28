using PharmacyProjectGRA.Application.DTOs.Users;
using PharmacyProjectGRA.Domain.Constants;

namespace PharmacyProjectGRA.Application.DTOs.Chat;

public class ChatBotReplyDto
{
    public Guid SessionId { get; set; }
    public string DetectedIntent { get; set; } = ChatIntentTypes.Unknown;
    public string ReplyMessage { get; set; } = string.Empty;
    public bool RequiresLocation { get; set; }
    public bool SessionEnded { get; set; }
    public IReadOnlyList<ChatMessageDto> NewMessages { get; set; } = [];
    public IReadOnlyList<UserPharmacySummaryDto> NearbyPharmacies { get; set; } = [];
    public IReadOnlyList<NearbyMedicineResultDto> MedicineResults { get; set; } = [];
    public UserHealthCardDto? HealthCard { get; set; }
    public UserLocationContextDto? LocationContext { get; set; }
    public IReadOnlyList<ChatBotActionDto> SuggestedActions { get; set; } = [];
}
