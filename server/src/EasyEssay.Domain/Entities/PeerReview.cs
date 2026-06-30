using System.Text.Json.Serialization;
using EasyEssay.Domain.ValueObjects;

namespace EasyEssay.Domain.Entities;

public class PeerReview
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string EssayId { get; set; } = string.Empty;
    public string ReviewerId { get; set; } = string.Empty;
    public int GrammarScore { get; set; } = 100;
    public int StyleScore { get; set; } = 100;
    public int ClarityScore { get; set; } = 100;
    public int StructureScore { get; set; } = 100;
    public int ContentScore { get; set; } = 100;
    public int ResearchScore { get; set; } = 100;
    public int OverallScore { get; set; } = 600;
    public List<RubricScore> RubricScores { get; set; } = new();
    public List<CorrectionObject> Corrections { get; set; } = new();
    public string? ReviewComment { get; set; }
    public bool IsSubmitted { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation
    [JsonIgnore]
    public Essay? Essay { get; set; }
    [JsonIgnore]
    public ICollection<PeerReviewLike> Likes { get; set; } = new List<PeerReviewLike>();
}
