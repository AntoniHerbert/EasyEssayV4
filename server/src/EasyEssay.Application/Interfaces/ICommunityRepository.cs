using EasyEssay.Domain.Entities;

namespace EasyEssay.Application.Interfaces;

public interface ICommunityRepository
{
    Task<List<Community>> GetAllAsync(int limit, DateTimeOffset? cursor, string? userIdFilter, string? searchQuery);
    Task<Community?> GetByIdAsync(string id);
    Task<Community> CreateAsync(string leaderId, string leaderName, string code, string name, string? description, bool isPublic);
    Task<Community?> UpdateAsync(string id, string? name, string? description, bool? isPublic);
    Task<Community?> UpdateLeaderAsync(string id, string leaderId, string leaderName);
    Task DeleteAsync(string id);

    Task<CommunityMember?> GetMemberAsync(string communityId, string userId);
    Task<List<CommunityMember>> GetMembersAsync(string communityId);
    Task<CommunityMember> AddMemberAsync(string communityId, string userId, string username, string role);
    Task RemoveMemberAsync(string communityId, string userId);
    Task UpdateMemberCountAsync(string communityId, int delta);
    Task<List<Community>> GetUserCommunitiesAsync(string userId);
    Task<List<CommunityMember>> GetUserMembershipsWithCommunitiesAsync(string userId);
    Task<CommunityMember?> UpdateMemberRoleAsync(string communityId, string userId, string role);

    Task<List<JoinRequest>> GetJoinRequestsAsync(string communityId);
    Task<JoinRequest?> GetJoinRequestAsync(string communityId, string userId);
    Task<List<JoinRequest>> GetUserPendingRequestsAsync(string userId);
    Task<JoinRequest> CreateJoinRequestAsync(string communityId, string userId, string username);
    Task<JoinRequest?> UpdateJoinRequestAsync(string requestId, string status, string responderId);

    Task<List<CommunityTopic>> GetTopicsAsync(string communityId);
    Task<CommunityTopic?> GetTopicAsync(string topicId);
    Task<CommunityTopic> CreateTopicAsync(string communityId, string userId, string username, string title, string? description, DateTimeOffset? deadline, bool isActive);
    Task<CommunityTopic?> UpdateTopicAsync(string topicId, string? title, string? description, DateTimeOffset? deadline, bool? isActive);

    Task<List<TopicSubmission>> GetSubmissionsAsync(string contextId, string source);
    Task<TopicSubmission?> GetSubmissionAsync(string contextId, string userId, string source);
    Task<TopicSubmission> CreateSubmissionAsync(string userId, string username, string essayId, string source, string? topicId, string? exploreContentId);
    Task<TopicSubmission?> MarkSubmissionReviewedAsync(string submissionId, string reviewerId);
    Task<TopicSubmission?> GetSubmissionByEssayIdAsync(string essayId);
}
