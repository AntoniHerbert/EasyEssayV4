using System.Text.Json.Serialization;

namespace EasyEssay.Domain.Entities;

public class Community
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string LeaderId { get; set; } = string.Empty;
    public string LeaderName { get; set; } = string.Empty;
    public int MemberCount { get; set; } = 1;
    public bool IsPublic { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation
    [JsonIgnore]
    public ICollection<CommunityMember> Members { get; set; } = new List<CommunityMember>();
    [JsonIgnore]
    public ICollection<CommunityTopic> Topics { get; set; } = new List<CommunityTopic>();
    [JsonIgnore]
    public ICollection<JoinRequest> JoinRequests { get; set; } = new List<JoinRequest>();
}

public class CommunityMember
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string CommunityId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = "member";
    public DateTimeOffset JoinedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation
    [JsonIgnore]
    public Community? Community { get; set; }
}

public class CommunityTopic
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string CommunityId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string CreatedById { get; set; } = string.Empty;
    public string CreatedByName { get; set; } = string.Empty;
    public DateTimeOffset? Deadline { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation
    [JsonIgnore]
    public Community? Community { get; set; }
    [JsonIgnore]
    public ICollection<TopicSubmission> Submissions { get; set; } = new List<TopicSubmission>();
}

public class TopicSubmission
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string EssayId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Source { get; set; } = "community";
    public string? TopicId { get; set; }
    public string? ExploreContentId { get; set; }
    public bool IsReviewed { get; set; }
    public string? ReviewedById { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation
    [JsonIgnore]
    public CommunityTopic? Topic { get; set; }
}

public class JoinRequest
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string CommunityId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Status { get; set; } = "pending";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? RespondedAt { get; set; }
    public string? RespondedById { get; set; }

    // Navigation
    [JsonIgnore]
    public Community? Community { get; set; }
}
