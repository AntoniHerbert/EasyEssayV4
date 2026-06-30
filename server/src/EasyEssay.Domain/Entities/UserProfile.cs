using System.Text.Json.Serialization;

namespace EasyEssay.Domain.Entities;

public class UserProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string UserId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public string? Avatar { get; set; }
    public int TotalEssays { get; set; }
    public int TotalWords { get; set; }
    public int AverageScore { get; set; }
    public int Streak { get; set; }
    public int Level { get; set; } = 1;
    public int Experience { get; set; }
    public DateTimeOffset JoinedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset LastActiveAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation
    [JsonIgnore]
    public User? User { get; set; }
}
