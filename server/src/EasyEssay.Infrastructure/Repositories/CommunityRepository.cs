using EasyEssay.Application.Interfaces;
using EasyEssay.Domain.Entities;
using EasyEssay.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EasyEssay.Infrastructure.Repositories;

public class CommunityRepository : ICommunityRepository
{
    private readonly EasyEssayDbContext _db;
    public CommunityRepository(EasyEssayDbContext db) => _db = db;

    public async Task<List<Community>> GetAllAsync(int limit, DateTimeOffset? cursor, string? userIdFilter, string? searchQuery)
    {
        var q = _db.Communities.AsQueryable();
        if (!string.IsNullOrEmpty(searchQuery)) q = q.Where(c => EF.Functions.ILike(c.Name, $"%{searchQuery}%"));
        if (cursor.HasValue) q = q.Where(c => c.CreatedAt < cursor.Value);
        if (!string.IsNullOrEmpty(userIdFilter))
        {
            var memberIds = await _db.CommunityMembers.Where(m => m.UserId == userIdFilter).Select(m => m.CommunityId).ToListAsync();
            q = q.Where(c => memberIds.Contains(c.Id));
        }
        return await q.OrderByDescending(c => c.CreatedAt).Take(limit).ToListAsync();
    }

    public async Task<Community?> GetByIdAsync(string id) => await _db.Communities.FindAsync(id);

    public async Task<Community> CreateAsync(string leaderId, string leaderName, string code, string name, string? description, bool isPublic)
    {
        var c = new Community { LeaderId = leaderId, LeaderName = leaderName, Code = code, Name = name, Description = description, IsPublic = isPublic };
        _db.Communities.Add(c); await _db.SaveChangesAsync(); return c;
    }

    public async Task<Community?> UpdateAsync(string id, string? name, string? description, bool? isPublic)
    {
        var c = await _db.Communities.FindAsync(id); if (c == null) return null;
        if (name != null) c.Name = name; if (description != null) c.Description = description; if (isPublic.HasValue) c.IsPublic = isPublic.Value;
        c.UpdatedAt = DateTimeOffset.UtcNow; await _db.SaveChangesAsync(); return c;
    }

    public async Task<Community?> UpdateLeaderAsync(string id, string leaderId, string leaderName)
    {
        var c = await _db.Communities.FindAsync(id); if (c == null) return null;
        c.LeaderId = leaderId; c.LeaderName = leaderName; c.UpdatedAt = DateTimeOffset.UtcNow; await _db.SaveChangesAsync(); return c;
    }

    public async Task DeleteAsync(string id) { var c = await _db.Communities.FindAsync(id); if (c != null) { _db.Communities.Remove(c); await _db.SaveChangesAsync(); } }

    public async Task<CommunityMember?> GetMemberAsync(string communityId, string userId) => await _db.CommunityMembers.FirstOrDefaultAsync(m => m.CommunityId == communityId && m.UserId == userId);
    public async Task<List<CommunityMember>> GetMembersAsync(string communityId) => await _db.CommunityMembers.Where(m => m.CommunityId == communityId).ToListAsync();

    public async Task<CommunityMember> AddMemberAsync(string communityId, string userId, string username, string role)
    {
        var m = new CommunityMember { CommunityId = communityId, UserId = userId, Username = username, Role = role };
        _db.CommunityMembers.Add(m); await _db.SaveChangesAsync(); return m;
    }

    public async Task RemoveMemberAsync(string communityId, string userId)
    {
        var m = await _db.CommunityMembers.FirstOrDefaultAsync(x => x.CommunityId == communityId && x.UserId == userId);
        if (m != null) { _db.CommunityMembers.Remove(m); await _db.SaveChangesAsync(); }
    }

    public async Task UpdateMemberCountAsync(string communityId, int delta)
    {
        var c = await _db.Communities.FindAsync(communityId);
        if (c != null) { c.MemberCount += delta; await _db.SaveChangesAsync(); }
    }

    public async Task<List<Community>> GetUserCommunitiesAsync(string userId)
    {
        var ids = await _db.CommunityMembers.Where(m => m.UserId == userId).Select(m => m.CommunityId).ToListAsync();
        return await _db.Communities.Where(c => ids.Contains(c.Id)).ToListAsync();
    }

    public async Task<List<CommunityMember>> GetUserMembershipsWithCommunitiesAsync(string userId)
        => await _db.CommunityMembers.Include(m => m.Community).Where(m => m.UserId == userId).ToListAsync();

    public async Task<CommunityMember?> UpdateMemberRoleAsync(string communityId, string userId, string role)
    {
        var m = await _db.CommunityMembers.FirstOrDefaultAsync(x => x.CommunityId == communityId && x.UserId == userId);
        if (m == null) return null; m.Role = role; await _db.SaveChangesAsync(); return m;
    }

    public async Task<List<JoinRequest>> GetJoinRequestsAsync(string communityId) => await _db.JoinRequests.Where(r => r.CommunityId == communityId && r.Status == "pending").ToListAsync();
    public async Task<JoinRequest?> GetJoinRequestAsync(string communityId, string userId) => await _db.JoinRequests.FirstOrDefaultAsync(r => r.CommunityId == communityId && r.UserId == userId);
    public async Task<List<JoinRequest>> GetUserPendingRequestsAsync(string userId) => await _db.JoinRequests.Where(r => r.UserId == userId && r.Status == "pending").ToListAsync();

    public async Task<JoinRequest> CreateJoinRequestAsync(string communityId, string userId, string username)
    {
        var r = new JoinRequest { CommunityId = communityId, UserId = userId, Username = username };
        _db.JoinRequests.Add(r); await _db.SaveChangesAsync(); return r;
    }

    public async Task<JoinRequest?> UpdateJoinRequestAsync(string requestId, string status, string responderId)
    {
        var r = await _db.JoinRequests.FindAsync(requestId); if (r == null) return null;
        r.Status = status; r.RespondedById = responderId; r.RespondedAt = DateTimeOffset.UtcNow; await _db.SaveChangesAsync(); return r;
    }

    public async Task<List<CommunityTopic>> GetTopicsAsync(string communityId) => await _db.CommunityTopics.Where(t => t.CommunityId == communityId).OrderByDescending(t => t.CreatedAt).ToListAsync();
    public async Task<CommunityTopic?> GetTopicAsync(string topicId) => await _db.CommunityTopics.FindAsync(topicId);

    public async Task<CommunityTopic> CreateTopicAsync(string communityId, string userId, string username, string title, string? description, DateTimeOffset? deadline, bool isActive)
    {
        var t = new CommunityTopic { CommunityId = communityId, CreatedById = userId, CreatedByName = username, Title = title, Description = description, Deadline = deadline, IsActive = isActive };
        _db.CommunityTopics.Add(t); await _db.SaveChangesAsync(); return t;
    }

    public async Task<CommunityTopic?> UpdateTopicAsync(string topicId, string? title, string? description, DateTimeOffset? deadline, bool? isActive)
    {
        var t = await _db.CommunityTopics.FindAsync(topicId); if (t == null) return null;
        if (title != null) t.Title = title; if (description != null) t.Description = description;
        if (deadline.HasValue) t.Deadline = deadline; if (isActive.HasValue) t.IsActive = isActive.Value;
        t.UpdatedAt = DateTimeOffset.UtcNow; await _db.SaveChangesAsync(); return t;
    }

    public async Task<List<TopicSubmission>> GetSubmissionsAsync(string contextId, string source)
    {
        if (source == "community") return await _db.TopicSubmissions.Where(s => s.TopicId == contextId).OrderByDescending(s => s.CreatedAt).ToListAsync();
        return await _db.TopicSubmissions.Where(s => s.ExploreContentId == contextId).OrderByDescending(s => s.CreatedAt).ToListAsync();
    }

    public async Task<TopicSubmission?> GetSubmissionAsync(string contextId, string userId, string source)
    {
        if (source == "community") return await _db.TopicSubmissions.FirstOrDefaultAsync(s => s.TopicId == contextId && s.UserId == userId);
        return await _db.TopicSubmissions.FirstOrDefaultAsync(s => s.ExploreContentId == contextId && s.UserId == userId);
    }

    public async Task<TopicSubmission> CreateSubmissionAsync(string userId, string username, string essayId, string source, string? topicId, string? exploreContentId)
    {
        var s = new TopicSubmission { UserId = userId, Username = username, EssayId = essayId, Source = source, TopicId = topicId, ExploreContentId = exploreContentId };
        _db.TopicSubmissions.Add(s); await _db.SaveChangesAsync(); return s;
    }

    public async Task<TopicSubmission?> MarkSubmissionReviewedAsync(string submissionId, string reviewerId)
    {
        var s = await _db.TopicSubmissions.FindAsync(submissionId); if (s == null) return null;
        s.IsReviewed = true; s.ReviewedById = reviewerId; s.ReviewedAt = DateTimeOffset.UtcNow; await _db.SaveChangesAsync(); return s;
    }

    public async Task<TopicSubmission?> GetSubmissionByEssayIdAsync(string essayId)
        => await _db.TopicSubmissions.FirstOrDefaultAsync(s => s.EssayId == essayId);
}
