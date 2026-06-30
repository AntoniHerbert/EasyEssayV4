using System.Text.Json.Serialization;

namespace EasyEssay.Domain.Entities;

public class EssayLike
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string EssayId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation
    [JsonIgnore]
    public Essay? Essay { get; set; }
}

public class PeerReviewLike
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string ReviewId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation
    [JsonIgnore]
    public PeerReview? Review { get; set; }
}
