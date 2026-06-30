using System.Text.Json.Serialization;
using EasyEssay.Domain.ValueObjects;

namespace EasyEssay.Application.DTOs;

// ===================== AUTH =====================
public record RegisterRequest(string Username, string Password, string DisplayName, string? Bio);
public record LoginRequest(string Username, string Password);
public record AuthResponse(string Id, string Username);

// ===================== PROFILE =====================
public record CreateProfileRequest(string DisplayName, string? Bio, string? Avatar);
public record UpdateProfileRequest(string? DisplayName, string? Bio, string? Avatar);
public record ProfileResponse(
    string Id, string UserId, string DisplayName, string? Bio, string? Avatar,
    int TotalEssays, int TotalWords, int AverageScore, int Streak,
    int Level, int Experience, DateTimeOffset JoinedAt, DateTimeOffset LastActiveAt, string? Username);

// ===================== FRIENDSHIP =====================
public record CreateFriendshipRequest(string AddresseeId);
public record UpdateFriendshipRequest(string Status);

// ===================== MESSAGE =====================
public record CreateMessageRequest(string ToUserId, string Message, string? Type, string? RelatedEssayId);

// ===================== ESSAY =====================
public record CreateEssayRequest(string Title, string Content, bool IsPublic, string? EssayType, string? RubricName, List<RubricCategory>? Rubric);
public record UpdateEssayRequest(string? Title, string? Content, bool? IsPublic, string? EssayType, string? RubricName, List<RubricCategory>? Rubric);
public record AnalyzeRequest(string Language);

// ===================== PEER REVIEW =====================
public record CreatePeerReviewRequest(
    int GrammarScore, int StyleScore, int ClarityScore, int StructureScore,
    int ContentScore, int ResearchScore, int OverallScore,
    List<RubricScore>? RubricScores, List<CorrectionObject>? Corrections,
    string? ReviewComment, bool IsSubmitted);

public record UpdatePeerReviewRequest(
    int? GrammarScore, int? StyleScore, int? ClarityScore, int? StructureScore,
    int? ContentScore, int? ResearchScore, int? OverallScore,
    List<RubricScore>? RubricScores, List<CorrectionObject>? Corrections,
    string? ReviewComment, bool? IsSubmitted);

public record AddCorrectionRequest(
    string Category, string SelectedText, int TextStartIndex, int TextEndIndex,
    string Comment, int? GrammarScore, int? StyleScore, int? ClarityScore,
    int? StructureScore, int? ContentScore, int? ResearchScore, int? OverallScore,
    List<RubricScore>? RubricScores);

// ===================== COMMUNITY =====================
public record CreateCommunityRequest(string Name, string? Description, bool? IsPublic);
public record UpdateCommunityRequest(string? Name, string? Description, bool? IsPublic);
public record TransferLeadershipRequest(string NewLeaderId);
public record CreateTopicRequest(string Title, string? Description, bool? IsActive, string? Deadline);
public record UpdateTopicRequest(string? Title, string? Description, bool? IsActive, string? Deadline);
public record CreateSubmissionRequest(string Title, string Content);

// ===================== EXPLORE =====================
public record CreateExploreItemRequest(string Type, string Title, string? Subtitle, Dictionary<string, object>? Payload, string? Language);

// ===================== COMMON RESPONSES =====================
public record PaginatedResponse<T>(List<T> Data, string? NextCursor);
public record LikeStatusResponse(int Count, bool IsLiked);
public record EssayLikeResponse(int Count, bool IsLiked);
