namespace PharmacyProjectGRA.Application.DTOs.Users;

public class PharmacyRatingResultDto
{
    public Guid PharmacyId { get; set; }
    public int UserScore { get; set; }
    public string? UserComment { get; set; }
    public double AverageRating { get; set; }
    public int RatingsCount { get; set; }
}
