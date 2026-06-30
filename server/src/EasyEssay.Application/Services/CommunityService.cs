using EasyEssay.Application.DTOs;
using EasyEssay.Application.Interfaces;
using EasyEssay.Domain.Entities;

namespace EasyEssay.Application.Services;

public class CommunityService
{
    private readonly ICommunityRepository _repo;
    private readonly IProfileRepository _profileRepo;
    private readonly IUserRepository _userRepo;
    private readonly IEssayRepository _essayRepo;
    private readonly IReviewRepository _reviewRepo;
    private readonly IUnitOfWork _unitOfWork;

    public CommunityService(ICommunityRepository repo, IProfileRepository profileRepo, IUserRepository userRepo,
        IEssayRepository essayRepo, IReviewRepository reviewRepo, IUnitOfWork unitOfWork)
    { _repo = repo; _profileRepo = profileRepo; _userRepo = userRepo; _essayRepo = essayRepo; _reviewRepo = reviewRepo; _unitOfWork = unitOfWork; }

    private async Task<(string Username, string DisplayName)> GetIdentityAsync(string userId)
    {
        var u = await _userRepo.GetByIdAsync(userId);
        var p = await _profileRepo.GetWithAuthByUserIdAsync(userId);
        return (u?.Username ?? "unknown", p?.Profile.DisplayName ?? "Unknown");
    }

    private static string GenerateCode()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var rng = new Random();
        return new string(Enumerable.Range(0, 6).Select(_ => chars[rng.Next(chars.Length)]).ToArray());
    }

    public async Task<List<Community>> GetCommunitiesAsync(string? userIdFilter, int limit, string? cursorStr, string? searchQuery)
    {
        if (limit == 0) limit = 20;
        DateTimeOffset? cursor = null;
        if (!string.IsNullOrEmpty(cursorStr) && DateTimeOffset.TryParse(cursorStr, out var p)) cursor = p;
        return await _repo.GetAllAsync(limit, cursor, userIdFilter, searchQuery);
    }

    public async Task<Community?> GetCommunityAsync(string id) => await _repo.GetByIdAsync(id);

    public async Task<Community> CreateAsync(string userId, CreateCommunityRequest r)
    {
        var (username, displayName) = await GetIdentityAsync(userId);
        var code = GenerateCode();
        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var c = await _repo.CreateAsync(userId, displayName, code, r.Name, r.Description, r.IsPublic ?? true);
            await _repo.AddMemberAsync(c.Id, userId, username, "leader");
            await _repo.UpdateMemberCountAsync(c.Id, 1);
            await _unitOfWork.CommitTransactionAsync();
            return c;
        }
        catch { await _unitOfWork.RollbackTransactionAsync(); throw; }
    }

    public async Task<Community?> UpdateAsync(string id, string userId, UpdateCommunityRequest r)
    {
        var c = await _repo.GetByIdAsync(id);
        if (c == null) throw new KeyNotFoundException("NOT_FOUND");
        if (c.LeaderId != userId) throw new UnauthorizedAccessException("FORBIDDEN");
        return await _repo.UpdateAsync(id, r.Name, r.Description, r.IsPublic);
    }

    public async Task DeleteAsync(string id, string userId)
    {
        var c = await _repo.GetByIdAsync(id);
        if (c == null) throw new KeyNotFoundException("NOT_FOUND");
        if (c.LeaderId != userId) throw new UnauthorizedAccessException("FORBIDDEN");
        await _repo.DeleteAsync(id);
    }

    public async Task<List<CommunityMember>> GetMembersAsync(string communityId) => await _repo.GetMembersAsync(communityId);

    public async Task<object> JoinAsync(string communityId, string userId)
    {
        var c = await _repo.GetByIdAsync(communityId);
        if (c == null) throw new KeyNotFoundException("NOT_FOUND");
        if (await _repo.GetMemberAsync(communityId, userId) != null) throw new InvalidOperationException("ALREADY_MEMBER");
        var (username, _) = await GetIdentityAsync(userId);

        if (!c.IsPublic)
        {
            var existing = await _repo.GetJoinRequestAsync(communityId, userId);
            if (existing != null && existing.Status == "pending") throw new InvalidOperationException("REQUEST_PENDING");
            var req = await _repo.CreateJoinRequestAsync(communityId, userId, username);
            return new { type = "request", request = req };
        }

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var member = await _repo.AddMemberAsync(communityId, userId, username, "member");
            await _repo.UpdateMemberCountAsync(communityId, 1);
            await _unitOfWork.CommitTransactionAsync();
            return new { type = "member", member };
        }
        catch { await _unitOfWork.RollbackTransactionAsync(); throw; }
    }

    public async Task LeaveAsync(string communityId, string userId)
    {
        var c = await _repo.GetByIdAsync(communityId);
        if (c == null) throw new KeyNotFoundException("NOT_FOUND");
        if (c.LeaderId == userId) throw new InvalidOperationException("LEADER_CANNOT_LEAVE");
        await _unitOfWork.BeginTransactionAsync();
        try
        {
            await _repo.RemoveMemberAsync(communityId, userId);
            await _repo.UpdateMemberCountAsync(communityId, -1);
            await _unitOfWork.CommitTransactionAsync();
        }
        catch { await _unitOfWork.RollbackTransactionAsync(); throw; }
    }

    public async Task TransferLeadershipAsync(string communityId, string currentLeaderId, string newLeaderId)
    {
        var c = await _repo.GetByIdAsync(communityId);
        if (c == null) throw new KeyNotFoundException("NOT_FOUND");
        if (c.LeaderId != currentLeaderId) throw new UnauthorizedAccessException("FORBIDDEN");
        if (await _repo.GetMemberAsync(communityId, newLeaderId) == null) throw new InvalidOperationException("NEW_LEADER_NOT_MEMBER");
        var (_, displayName) = await GetIdentityAsync(newLeaderId);
        await _unitOfWork.BeginTransactionAsync();
        try
        {
            await _repo.UpdateMemberRoleAsync(communityId, newLeaderId, "leader");
            await _repo.UpdateMemberRoleAsync(communityId, currentLeaderId, "member");
            await _repo.UpdateLeaderAsync(communityId, newLeaderId, displayName);
            await _unitOfWork.CommitTransactionAsync();
        }
        catch { await _unitOfWork.RollbackTransactionAsync(); throw; }
    }

    public async Task<CommunityMember?> UpdateMemberRoleAsync(string communityId, string requesterId, string targetUserId, string newRole)
    {
        var requester = await _repo.GetMemberAsync(communityId, requesterId);
        if (requester == null || requester.Role != "leader") throw new UnauthorizedAccessException("FORBIDDEN");
        var c = await _repo.GetByIdAsync(communityId);
        if (c != null && c.LeaderId == targetUserId && newRole != "leader") throw new InvalidOperationException("CANNOT_DEMOTE_OWNER");
        return await _repo.UpdateMemberRoleAsync(communityId, targetUserId, newRole);
    }

    public async Task<List<JoinRequest>> GetJoinRequestsAsync(string communityId, string userId)
    {
        var c = await _repo.GetByIdAsync(communityId);
        if (c == null) throw new KeyNotFoundException("NOT_FOUND");
        if (c.LeaderId != userId) throw new UnauthorizedAccessException("FORBIDDEN");
        return await _repo.GetJoinRequestsAsync(communityId);
    }

    public async Task<object?> RespondJoinRequestAsync(string communityId, string leaderId, string requestId, string action)
    {
        var c = await _repo.GetByIdAsync(communityId);
        if (c == null) throw new KeyNotFoundException("NOT_FOUND");
        if (c.LeaderId != leaderId) throw new UnauthorizedAccessException("FORBIDDEN");
        if (action == "reject")
        {
            var updated = await _repo.UpdateJoinRequestAsync(requestId, "rejected", leaderId);
            return new { request = updated };
        }
        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var request = await _repo.UpdateJoinRequestAsync(requestId, "approved", leaderId);
            if (request == null) throw new KeyNotFoundException("REQUEST_NOT_FOUND");
            var existing = await _repo.GetMemberAsync(communityId, request.UserId);
            if (existing != null) { await _unitOfWork.CommitTransactionAsync(); return new { request, member = existing }; }
            var member = await _repo.AddMemberAsync(communityId, request.UserId, request.Username, "member");
            await _repo.UpdateMemberCountAsync(communityId, 1);
            await _unitOfWork.CommitTransactionAsync();
            return new { request, member };
        }
        catch { await _unitOfWork.RollbackTransactionAsync(); throw; }
    }

    public async Task<CommunityTopic> CreateTopicAsync(string userId, string communityId, CreateTopicRequest r)
    {
        var member = await _repo.GetMemberAsync(communityId, userId);
        if (member == null || member.Role != "leader") throw new UnauthorizedAccessException("FORBIDDEN");
        var (_, displayName) = await GetIdentityAsync(userId);
        DateTimeOffset? deadline = null;
        if (!string.IsNullOrEmpty(r.Deadline) && DateTimeOffset.TryParse(r.Deadline, out var d)) deadline = d;
        return await _repo.CreateTopicAsync(communityId, userId, displayName, r.Title, r.Description, deadline, r.IsActive ?? true);
    }

    public async Task<CommunityTopic?> UpdateTopicAsync(string topicId, string userId, UpdateTopicRequest r)
    {
        var topic = await _repo.GetTopicAsync(topicId);
        if (topic == null) throw new KeyNotFoundException("NOT_FOUND");
        var member = await _repo.GetMemberAsync(topic.CommunityId, userId);
        if (member == null || member.Role != "leader") throw new UnauthorizedAccessException("FORBIDDEN");
        DateTimeOffset? deadline = null;
        if (!string.IsNullOrEmpty(r.Deadline) && DateTimeOffset.TryParse(r.Deadline, out var d)) deadline = d;
        return await _repo.UpdateTopicAsync(topicId, r.Title, r.Description, deadline, r.IsActive);
    }

    public async Task<List<CommunityTopic>> GetTopicsAsync(string communityId) => await _repo.GetTopicsAsync(communityId);
    public async Task<CommunityTopic?> GetTopicAsync(string topicId) => await _repo.GetTopicAsync(topicId);
    public async Task<List<JoinRequest>> GetUserPendingRequestsAsync(string userId) => await _repo.GetUserPendingRequestsAsync(userId);
    public async Task<List<Community>> GetUserCommunitiesAsync(string userId) => await _repo.GetUserCommunitiesAsync(userId);

    public async Task<List<object>> GetUserCommunitiesWithDetailsAsync(string userId)
    {
        var memberships = await _repo.GetUserMembershipsWithCommunitiesAsync(userId);
        return memberships.Select(m => new {
            m.Id, m.CommunityId, m.UserId, m.Username, m.Role, m.JoinedAt,
            community = new {
                m.Community!.Id, m.Community.Code, m.Community.Name, m.Community.Description,
                m.Community.LeaderId, m.Community.LeaderName, m.Community.MemberCount,
                m.Community.IsPublic, m.Community.CreatedAt, m.Community.UpdatedAt
            }
        }).Cast<object>().ToList();
    }
    public async Task<TopicSubmission?> MarkSubmissionReviewedAsync(string id, string reviewerId) => await _repo.MarkSubmissionReviewedAsync(id, reviewerId);

    public async Task<object> CreateSubmissionAsync(string userId, string contextId, string source, CreateSubmissionRequest r)
    {
        if (source == "community")
        {
            var topic = await _repo.GetTopicAsync(contextId);
            if (topic == null) throw new KeyNotFoundException("NOT_FOUND");
            if (!topic.IsActive) throw new InvalidOperationException("TOPIC_CLOSED");
            if (await _repo.GetMemberAsync(topic.CommunityId, userId) == null) throw new UnauthorizedAccessException("FORBIDDEN");
        }
        if (await _repo.GetSubmissionAsync(contextId, userId, source) != null)
            throw new InvalidOperationException("ALREADY_SUBMITTED");

        var (username, displayName) = await GetIdentityAsync(userId);
        var wc = r.Content.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        var authorName = displayName == "Unknown" ? "Anonymous" : displayName;

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var essayId = await _essayRepo.CreateBasicEssayAsync(r.Title, r.Content, userId, authorName, wc);
            string? topicId = source == "community" ? contextId : null;
            string? exploreId = source == "explore" ? contextId : null;
            var sub = await _repo.CreateSubmissionAsync(userId, username, essayId, source, topicId, exploreId);
            await _unitOfWork.CommitTransactionAsync();
            return new { sub.Id, sub.EssayId, sub.UserId, sub.Username, sub.Source, sub.CreatedAt };
        }
        catch { await _unitOfWork.RollbackTransactionAsync(); throw; }
    }

    public async Task<List<TopicSubmission>> GetSubmissionsAsync(string contextId, string source) => await _repo.GetSubmissionsAsync(contextId, source);
}
