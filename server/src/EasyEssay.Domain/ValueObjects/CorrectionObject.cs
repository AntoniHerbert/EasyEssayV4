using System.Text.Json.Serialization;

namespace EasyEssay.Domain.ValueObjects;

public class CorrectionObject
{
    [JsonPropertyName("category")]
    public string Category { get; set; } = string.Empty;

    [JsonPropertyName("selectedText")]
    public string SelectedText { get; set; } = string.Empty;

    [JsonPropertyName("textStartIndex")]
    public int TextStartIndex { get; set; }

    [JsonPropertyName("textEndIndex")]
    public int TextEndIndex { get; set; }

    [JsonPropertyName("comment")]
    public string Comment { get; set; } = string.Empty;
}
