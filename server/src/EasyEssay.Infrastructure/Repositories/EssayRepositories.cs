using EasyEssay.Application.Interfaces;
using EasyEssay.Domain.Entities;
using EasyEssay.Domain.ValueObjects;
using EasyEssay.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EasyEssay.Infrastructure.Repositories;

public class EssayRepository : IEssayRepository
{
    private readonly EasyEssayDbContext _db;
    public EssayRepository(EasyEssayDbContext db) => _db = db;

    public async Task<EnrichedEssay?> GetByIdAsync(string id)
    {
        var essay = await _db.Essays.FindAsync(id);
        if (essay == null) return null;
        // Check if essay is part of a community submission
        var sub = await _db.TopicSubmissions.FirstOrDefaultAsync(s => s.EssayId == id);
        string? communityId = null, communityName = null, topicTitle = null, source = null;
        if (sub != null)
        {
            source = sub.Source;
            if (sub.TopicId != null)
            {
                var topic = await _db.CommunityTopics.FindAsync(sub.TopicId);
                if (topic != null) { topicTitle = topic.Title; communityId = topic.CommunityId; var comm = await _db.Communities.FindAsync(topic.CommunityId); communityName = comm?.Name; }
            }
        }
        return new EnrichedEssay { Essay = essay, CommunityId = communityId, CommunityName = communityName, TopicTitle = topicTitle, Source = source };
    }

    public async Task<List<EnrichedEssay>> GetAllAsync(EssayFilter filter)
    {
        var q = _db.Essays.AsQueryable();
        if (filter.IsPublic.HasValue) q = q.Where(e => e.IsPublic == filter.IsPublic.Value);
        if (filter.AuthorId != null) q = q.Where(e => e.AuthorId == filter.AuthorId);
        if (filter.ExcludeAuthorId != null) q = q.Where(e => e.AuthorId != filter.ExcludeAuthorId);
        if (!string.IsNullOrEmpty(filter.SearchQuery)) q = q.Where(e => EF.Functions.ILike(e.Title, $"%{filter.SearchQuery}%"));
        if (filter.StatusFilter == "analyzed") q = q.Where(e => e.IsAnalyzed);
        if (filter.StatusFilter == "pending") q = q.Where(e => !e.IsAnalyzed);
        if (filter.Cursor.HasValue) q = q.Where(e => e.CreatedAt < filter.Cursor.Value);
        q = q.OrderByDescending(e => e.CreatedAt).Take(filter.Limit);
        var essays = await q.ToListAsync();
        return essays.Select(e => new EnrichedEssay { Essay = e }).ToList();
    }

    public async Task<Essay> CreateAsync(string title, string content, string authorId, string authorName, int wordCount, bool isPublic, string? essayType, List<RubricCategory>? rubric, string? rubricName)
    {
        var essay = new Essay { Title = title, Content = content, AuthorId = authorId, AuthorName = authorName, WordCount = wordCount, IsPublic = isPublic, EssayType = essayType, Rubric = rubric ?? new(), RubricName = rubricName };
        _db.Essays.Add(essay);
        await _db.SaveChangesAsync();
        return essay;
    }

    public async Task<Essay?> UpdateAsync(string id, string? title, string? content, int? wordCount, bool? isPublic, string? essayType, bool? isAnalyzed, List<RubricCategory>? rubric, string? rubricName)
    {
        var e = await _db.Essays.FindAsync(id);
        if (e == null) return null;
        if (title != null) e.Title = title;
        if (content != null) e.Content = content;
        if (wordCount.HasValue) e.WordCount = wordCount.Value;
        if (isPublic.HasValue) e.IsPublic = isPublic.Value;
        if (essayType != null) e.EssayType = essayType;
        if (isAnalyzed.HasValue) e.IsAnalyzed = isAnalyzed.Value;
        if (rubric != null) e.Rubric = rubric;
        if (rubricName != null) e.RubricName = rubricName;
        e.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync();
        return e;
    }

    public async Task<bool> DeleteAsync(string id) { var e = await _db.Essays.FindAsync(id); if (e == null) return false; _db.Essays.Remove(e); await _db.SaveChangesAsync(); return true; }

    public async Task<string> CreateBasicEssayAsync(string title, string content, string authorId, string authorName, int wordCount)
    {
        var essay = new Essay { Title = title, Content = content, AuthorId = authorId, AuthorName = authorName, WordCount = wordCount, IsPublic = false };
        _db.Essays.Add(essay);
        await _db.SaveChangesAsync();
        return essay.Id;
    }

    public async Task UpdateEssayStatsAsync(string essayId, int reviewCount, int averageScore)
    {
        var e = await _db.Essays.FindAsync(essayId);
        if (e != null) { e.ReviewCount = reviewCount; e.AverageScore = averageScore; await _db.SaveChangesAsync(); }
    }
}

public class ReviewRepository : IReviewRepository
{
    private readonly EasyEssayDbContext _db;
    public ReviewRepository(EasyEssayDbContext db) => _db = db;

    public async Task<EssayStats> GetEssayStatsAsync(string essayId)
    {
        var reviews = await _db.PeerReviews.Where(r => r.EssayId == essayId && r.IsSubmitted).ToListAsync();
        return new EssayStats { Count = reviews.Count, Average = reviews.Count > 0 ? (int)reviews.Average(r => r.OverallScore) : 0 };
    }

    public async Task<List<PeerReview>> GetByEssayIdAsync(string essayId, int limit, DateTimeOffset? cursor)
    {
        var q = _db.PeerReviews.Where(r => r.EssayId == essayId);
        if (cursor.HasValue) q = q.Where(r => r.CreatedAt < cursor.Value);
        return await q.OrderByDescending(r => r.CreatedAt).Take(limit).ToListAsync();
    }

    public async Task<PeerReview?> GetByEssayAndReviewerAsync(string essayId, string reviewerId) => await _db.PeerReviews.FirstOrDefaultAsync(r => r.EssayId == essayId && r.ReviewerId == reviewerId);
    public async Task<PeerReview?> GetByIdAsync(string id) => await _db.PeerReviews.FindAsync(id);

    public async Task<PeerReview> CreateAsync(PeerReview review) { _db.PeerReviews.Add(review); await _db.SaveChangesAsync(); return review; }
    public async Task<PeerReview?> UpdateAsync(PeerReview review) { _db.PeerReviews.Update(review); await _db.SaveChangesAsync(); return review; }

    public async Task DeleteByEssayIdAsync(string essayId)
    {
        var reviews = await _db.PeerReviews.Where(r => r.EssayId == essayId).ToListAsync();
        _db.PeerReviews.RemoveRange(reviews);
        var likes = await _db.PeerReviewLikes.Where(l => reviews.Select(r => r.Id).Contains(l.ReviewId)).ToListAsync();
        _db.PeerReviewLikes.RemoveRange(likes);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> IsEssayReviewedByAsync(string essayId, string reviewerId) => await _db.PeerReviews.AnyAsync(r => r.EssayId == essayId && r.ReviewerId == reviewerId);
    public async Task<int> GetLikeCountAsync(string reviewId) => await _db.PeerReviewLikes.CountAsync(l => l.ReviewId == reviewId);
    public async Task<bool> HasUserLikedAsync(string reviewId, string userId) => await _db.PeerReviewLikes.AnyAsync(l => l.ReviewId == reviewId && l.UserId == userId);
    public async Task AddLikeAsync(string reviewId, string userId) { _db.PeerReviewLikes.Add(new PeerReviewLike { ReviewId = reviewId, UserId = userId }); await _db.SaveChangesAsync(); }
    public async Task RemoveLikeAsync(string reviewId, string userId) { var l = await _db.PeerReviewLikes.FirstOrDefaultAsync(l => l.ReviewId == reviewId && l.UserId == userId); if (l != null) { _db.PeerReviewLikes.Remove(l); await _db.SaveChangesAsync(); } }
}

public class EssayLikeRepository : IEssayLikeRepository
{
    private readonly EasyEssayDbContext _db;
    public EssayLikeRepository(EasyEssayDbContext db) => _db = db;

    public async Task<int> CountAsync(string essayId) => await _db.EssayLikes.CountAsync(l => l.EssayId == essayId);
    public async Task<EssayLike> CreateAsync(string essayId, string userId) { var l = new EssayLike { EssayId = essayId, UserId = userId }; _db.EssayLikes.Add(l); await _db.SaveChangesAsync(); return l; }
    public async Task<bool> DeleteAsync(string essayId, string userId) { var l = await _db.EssayLikes.FirstOrDefaultAsync(x => x.EssayId == essayId && x.UserId == userId); if (l == null) return false; _db.EssayLikes.Remove(l); await _db.SaveChangesAsync(); return true; }
    public async Task<bool> ExistsAsync(string essayId, string userId) => await _db.EssayLikes.AnyAsync(l => l.EssayId == essayId && l.UserId == userId);
    public async Task DeleteByEssayIdAsync(string essayId) { var likes = await _db.EssayLikes.Where(l => l.EssayId == essayId).ToListAsync(); _db.EssayLikes.RemoveRange(likes); await _db.SaveChangesAsync(); }
}
