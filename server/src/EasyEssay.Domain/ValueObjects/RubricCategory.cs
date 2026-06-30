using System.Text.Json.Serialization;

namespace EasyEssay.Domain.ValueObjects;

public class RubricCategory
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("maxScore")]
    public int MaxScore { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }
}
