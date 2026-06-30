using EasyEssay.Domain.Entities;
using EasyEssay.Domain.ValueObjects;

namespace EasyEssay.Application.Interfaces;

public class EssayFilter
{
    public bool? IsPublic { get; set; }
    public string? AuthorId { get; set; }
    public int Limit { get; set; } = 10;
    public DateTimeOffset? Cursor { get; set; }
    public string? ExcludeAuthorId { get; set; }
    public string? SearchQuery { get; set; }
    public string? StatusFilter { get; set; }
    public string? CommunityId { get; set; }
    public string? TopicId { get; set; }
}

public class EnrichedEssay
{
    public Essay Essay { get; set; } = null!;
    public string? CommunityId { get; set; }
    public string? CommunityName { get; set; }
    public string? TopicTitle { get; set; }
    public string? Source { get; set; }
}

public class EssayStats
{
    public int Count { get; set; }
    public int Average { get; set; }
}

public interface IEssayRepository
{
    Task<EnrichedEssay?> GetByIdAsync(string id);
    Task<List<EnrichedEssay>> GetAllAsync(EssayFilter filter);
    Task<Essay> CreateAsync(string title, string content, string authorId, string authorName, int wordCount, bool isPublic, string? essayType, List<RubricCategory>? rubric, string? rubricName);
    Task<Essay?> UpdateAsync(string id, string? title, string? content, int? wordCount, bool? isPublic, string? essayType, bool? isAnalyzed, List<RubricCategory>? rubric, string? rubricName);
    Task<bool> DeleteAsync(string id);
    Task<string> CreateBasicEssayAsync(string title, string content, string authorId, string authorName, int wordCount);
    Task UpdateEssayStatsAsync(string essayId, int reviewCount, int averageScore);
}

public interface IReviewRepository
{
    Task<EssayStats> GetEssayStatsAsync(string essayId);
    Task<List<PeerReview>> GetByEssayIdAsync(string essayId, int limit, DateTimeOffset? cursor);
    Task<PeerReview?> GetByEssayAndReviewerAsync(string essayId, string reviewerId);
    Task<PeerReview?> GetByIdAsync(string id);
    Task<PeerReview> CreateAsync(PeerReview review);
    Task<PeerReview?> UpdateAsync(PeerReview review);
    Task DeleteByEssayIdAsync(string essayId);
    Task<bool> IsEssayReviewedByAsync(string essayId, string reviewerId);
    Task<int> GetLikeCountAsync(string reviewId);
    Task<bool> HasUserLikedAsync(string reviewId, string userId);
    Task AddLikeAsync(string reviewId, string userId);
    Task RemoveLikeAsync(string reviewId, string userId);
}

public interface IEssayLikeRepository
{
    Task<int> CountAsync(string essayId);
    Task<EssayLike> CreateAsync(string essayId, string userId);
    Task<bool> DeleteAsync(string essayId, string userId);
    Task<bool> ExistsAsync(string essayId, string userId);
    Task DeleteByEssayIdAsync(string essayId);
}
