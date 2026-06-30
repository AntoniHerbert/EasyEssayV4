using EasyEssay.Application.DTOs;
using EasyEssay.Application.Interfaces;
using EasyEssay.Domain.Entities;
using EasyEssay.Domain.ValueObjects;

namespace EasyEssay.Application.Services;

public class ReviewService
{
    private readonly IReviewRepository _reviewRepo;
    private readonly IEssayRepository _essayRepo;
    private readonly ICommunityRepository _communityRepo;
    private readonly IUnitOfWork _unitOfWork;

    public ReviewService(IReviewRepository reviewRepo, IEssayRepository essayRepo, ICommunityRepository communityRepo, IUnitOfWork unitOfWork)
    { _reviewRepo = reviewRepo; _essayRepo = essayRepo; _communityRepo = communityRepo; _unitOfWork = unitOfWork; }

    public async Task<(List<PeerReview>, string?)> GetByEssayIdAsync(string essayId, string? cursorStr)
    {
        DateTimeOffset? cursor = null;
        if (!string.IsNullOrEmpty(cursorStr) && DateTimeOffset.TryParse(cursorStr, out var p)) cursor = p;
        var reviews = await _reviewRepo.GetByEssayIdAsync(essayId, 10, cursor);
        string? next = reviews.Count == 10 ? reviews[^1].CreatedAt.ToString("O") : null;
        return (reviews, next);
    }

    public async Task<(PeerReview Review, bool IsNew)> CreateAsync(string essayId, string reviewerId, CreatePeerReviewRequest r)
    {
        var essay = await _essayRepo.GetByIdAsync(essayId);
        if (essay == null) throw new KeyNotFoundException("ESSAY_NOT_FOUND");
        if (essay.Essay.AuthorId == reviewerId) throw new InvalidOperationException("CANNOT_REVIEW_OWN_ESSAY");

        var existing = await _reviewRepo.GetByEssayAndReviewerAsync(essayId, reviewerId);
        if (existing != null) return (existing, false);

        var review = new PeerReview
        {
            EssayId = essayId, ReviewerId = reviewerId,
            GrammarScore = r.GrammarScore, StyleScore = r.StyleScore, ClarityScore = r.ClarityScore,
            StructureScore = r.StructureScore, ContentScore = r.ContentScore, ResearchScore = r.ResearchScore,
            OverallScore = r.OverallScore, RubricScores = r.RubricScores ?? new(), Corrections = r.Corrections ?? new(),
            ReviewComment = r.ReviewComment, IsSubmitted = r.IsSubmitted
        };

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var created = await _reviewRepo.CreateAsync(review);
            var stats = await _reviewRepo.GetEssayStatsAsync(essayId);
            await _essayRepo.UpdateEssayStatsAsync(essayId, stats.Count, stats.Average);
            await _unitOfWork.CommitTransactionAsync();
            return (created, true);
        }
        catch { await _unitOfWork.RollbackTransactionAsync(); throw; }
    }

    public async Task<PeerReview?> UpdateAsync(string reviewId, string userId, UpdatePeerReviewRequest r)
    {
        var existing = await _reviewRepo.GetByIdAsync(reviewId);
        if (existing == null) throw new KeyNotFoundException("REVIEW_NOT_FOUND");
        if (existing.ReviewerId != userId) throw new UnauthorizedAccessException("FORBIDDEN_ACCESS");

        if (r.GrammarScore.HasValue) existing.GrammarScore = r.GrammarScore.Value;
        if (r.StyleScore.HasValue) existing.StyleScore = r.StyleScore.Value;
        if (r.ClarityScore.HasValue) existing.ClarityScore = r.ClarityScore.Value;
        if (r.StructureScore.HasValue) existing.StructureScore = r.StructureScore.Value;
        if (r.ContentScore.HasValue) existing.ContentScore = r.ContentScore.Value;
        if (r.ResearchScore.HasValue) existing.ResearchScore = r.ResearchScore.Value;
        if (r.OverallScore.HasValue) existing.OverallScore = r.OverallScore.Value;
        if (r.RubricScores != null) existing.RubricScores = r.RubricScores;
        if (r.Corrections != null) existing.Corrections = r.Corrections;
        if (r.ReviewComment != null) existing.ReviewComment = r.ReviewComment;
        if (r.IsSubmitted.HasValue) existing.IsSubmitted = r.IsSubmitted.Value;
        existing.UpdatedAt = DateTimeOffset.UtcNow;

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var updated = await _reviewRepo.UpdateAsync(existing);
            var stats = await _reviewRepo.GetEssayStatsAsync(existing.EssayId);
            await _essayRepo.UpdateEssayStatsAsync(existing.EssayId, stats.Count, stats.Average);

            // Auto-mark community submission as reviewed when review is submitted
            if (r.IsSubmitted == true)
            {
                var submission = await _communityRepo.GetSubmissionByEssayIdAsync(existing.EssayId);
                if (submission != null && !submission.IsReviewed)
                    await _communityRepo.MarkSubmissionReviewedAsync(submission.Id, userId);
            }

            await _unitOfWork.CommitTransactionAsync();
            return updated;
        }
        catch { await _unitOfWork.RollbackTransactionAsync(); throw; }
    }

    public async Task<LikeStatusResponse> GetLikeStatusAsync(string reviewId, string? userId)
    {
        var count = await _reviewRepo.GetLikeCountAsync(reviewId);
        var isLiked = userId != null && await _reviewRepo.HasUserLikedAsync(reviewId, userId);
        return new LikeStatusResponse(count, isLiked);
    }

    public async Task<LikeStatusResponse> ToggleLikeAsync(string reviewId, string userId)
    {
        var isLiked = await _reviewRepo.HasUserLikedAsync(reviewId, userId);
        if (isLiked) await _reviewRepo.RemoveLikeAsync(reviewId, userId);
        else await _reviewRepo.AddLikeAsync(reviewId, userId);
        var count = await _reviewRepo.GetLikeCountAsync(reviewId);
        return new LikeStatusResponse(count, !isLiked);
    }

    public async Task<PeerReview?> AddCorrectionAsync(string reviewId, string userId, AddCorrectionRequest r)
    {
        var existing = await _reviewRepo.GetByIdAsync(reviewId);
        if (existing == null) throw new KeyNotFoundException("REVIEW_NOT_FOUND");
        if (existing.ReviewerId != userId) throw new UnauthorizedAccessException("FORBIDDEN_ACCESS");
        if (existing.IsSubmitted) throw new InvalidOperationException("REVIEW_ALREADY_SUBMITTED");

        // Append correction
        existing.Corrections.Add(new CorrectionObject
        {
            Category = r.Category,
            SelectedText = r.SelectedText,
            TextStartIndex = r.TextStartIndex,
            TextEndIndex = r.TextEndIndex,
            Comment = r.Comment
        });

        // Update scores if provided
        if (r.GrammarScore.HasValue) existing.GrammarScore = r.GrammarScore.Value;
        if (r.StyleScore.HasValue) existing.StyleScore = r.StyleScore.Value;
        if (r.ClarityScore.HasValue) existing.ClarityScore = r.ClarityScore.Value;
        if (r.StructureScore.HasValue) existing.StructureScore = r.StructureScore.Value;
        if (r.ContentScore.HasValue) existing.ContentScore = r.ContentScore.Value;
        if (r.ResearchScore.HasValue) existing.ResearchScore = r.ResearchScore.Value;
        if (r.OverallScore.HasValue) existing.OverallScore = r.OverallScore.Value;
        if (r.RubricScores != null) existing.RubricScores = r.RubricScores;
        existing.UpdatedAt = DateTimeOffset.UtcNow;

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var updated = await _reviewRepo.UpdateAsync(existing);
            var stats = await _reviewRepo.GetEssayStatsAsync(existing.EssayId);
            await _essayRepo.UpdateEssayStatsAsync(existing.EssayId, stats.Count, stats.Average);
            await _unitOfWork.CommitTransactionAsync();
            return updated;
        }
        catch { await _unitOfWork.RollbackTransactionAsync(); throw; }
    }
}
