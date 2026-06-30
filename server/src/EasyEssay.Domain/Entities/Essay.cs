using System.Text.Json.Serialization;
using EasyEssay.Domain.ValueObjects;

namespace EasyEssay.Domain.Entities;

public class Essay
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string AuthorId { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public int WordCount { get; set; }
    public bool IsPublic { get; set; }
    public string? EssayType { get; set; }
    public bool IsAnalyzed { get; set; }
    public List<RubricCategory> Rubric { get; set; } = new();
    public string? RubricName { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public int ReviewCount { get; set; }
    public int AverageScore { get; set; }

    // Navigation
    [JsonIgnore]
    public ICollection<PeerReview> PeerReviews { get; set; } = new List<PeerReview>();
    [JsonIgnore]
    public ICollection<EssayLike> Likes { get; set; } = new List<EssayLike>();
}
