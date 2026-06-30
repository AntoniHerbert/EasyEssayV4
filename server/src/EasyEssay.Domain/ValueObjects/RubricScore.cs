using System.Text.Json.Serialization;

namespace EasyEssay.Domain.ValueObjects;

public class RubricScore
{
    [JsonPropertyName("categoryName")]
    public string CategoryName { get; set; } = string.Empty;

    [JsonPropertyName("score")]
    public int Score { get; set; }

    [JsonPropertyName("maxScore")]
    public int MaxScore { get; set; }

    [JsonPropertyName("feedback")]
    public string? Feedback { get; set; }
}
