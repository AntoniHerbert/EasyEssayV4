using System.Text.Json;
using System.Text.Json.Serialization;
using EasyEssay.Domain.Enums;

namespace EasyEssay.Domain.Entities;

public class ExploreItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public ExploreContentType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public string AuthorId { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public JsonDocument? Payload { get; set; }
    public int LikesCount { get; set; }
    public int SavesCount { get; set; }
    public bool IsFeatured { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public string? Language { get; set; } = "pt";

    // Navigation
    [JsonIgnore]
    public ICollection<ExploreLike> Likes { get; set; } = new List<ExploreLike>();
    [JsonIgnore]
    public ICollection<ExploreSave> Saves { get; set; } = new List<ExploreSave>();
}

public class ExploreLike
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string ExploreItemId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation
    [JsonIgnore]
    public ExploreItem? ExploreItem { get; set; }
}

public class ExploreSave
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string ExploreItemId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation
    [JsonIgnore]
    public ExploreItem? ExploreItem { get; set; }
}

public class Inspiration
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string? Source { get; set; }
    public string[] Tags { get; set; } = Array.Empty<string>();
    public string Difficulty { get; set; } = "intermediate";
    public int WordCount { get; set; }
    public int ReadTime { get; set; } = 5;
    public bool IsPublic { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
