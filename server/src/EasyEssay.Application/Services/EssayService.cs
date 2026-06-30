using EasyEssay.Application.DTOs;
using EasyEssay.Application.Interfaces;
using EasyEssay.Domain.Entities;
using EasyEssay.Domain.ValueObjects;
using Microsoft.Extensions.DependencyInjection;

namespace EasyEssay.Application.Services;

public class EssayService
{
    private readonly IEssayRepository _essayRepo;
    private readonly IProfileRepository _profileRepo;
    private readonly IReviewRepository _reviewRepo;
    private readonly IEssayLikeRepository _likeRepo;
    private readonly ICommunityRepository _communityRepo;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IUnitOfWork _unitOfWork;

    public EssayService(IEssayRepository essayRepo, IProfileRepository profileRepo,
        IReviewRepository reviewRepo, IEssayLikeRepository likeRepo, ICommunityRepository communityRepo,
        IUnitOfWork unitOfWork, IServiceScopeFactory scopeFactory)
    {
        _essayRepo = essayRepo; _profileRepo = profileRepo;
        _reviewRepo = reviewRepo; _likeRepo = likeRepo; _communityRepo = communityRepo;
        _unitOfWork = unitOfWork; _scopeFactory = scopeFactory;
    }

    public async Task<(List<EnrichedEssay>, string?)> GetEssaysAsync(EssayFilter filter, string? cursorStr, string userId)
    {
        filter.IsPublic ??= true;
        if (filter.AuthorId != null && userId == filter.AuthorId) filter.IsPublic = null;

        if (!string.IsNullOrEmpty(cursorStr) && DateTimeOffset.TryParse(cursorStr, out var p))
            filter.Cursor = p;
        if (filter.Limit == 0) filter.Limit = 10;

        var essays = await _essayRepo.GetAllAsync(filter);
        string? next = essays.Count == filter.Limit ? essays[^1].Essay.CreatedAt.ToString("O") : null;
        return (essays, next);
    }

    public async Task<EnrichedEssay?> GetEssayAsync(string id, string userId)
    {
        var e = await _essayRepo.GetByIdAsync(id);
        if (e == null) throw new KeyNotFoundException("ESSAY_NOT_FOUND");
        if (!e.Essay.IsPublic && e.Essay.AuthorId != userId)
        {
            // Allow access if user is a member of the community the essay was submitted to
            bool isCommunityMember = false;
            if (!string.IsNullOrEmpty(e.CommunityId))
            {
                var member = await _communityRepo.GetMemberAsync(e.CommunityId, userId);
                isCommunityMember = member != null;
            }
            if (!isCommunityMember)
                throw new UnauthorizedAccessException("FORBIDDEN_ACCESS");
        }
        return e;
    }

    public async Task<Essay> CreateAsync(string userId, CreateEssayRequest r)
    {
        var prof = await _profileRepo.GetWithAuthByUserIdAsync(userId);
        var name = prof?.Profile.DisplayName ?? "Anonymous";
        var wc = r.Content.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        var essay = await _essayRepo.CreateAsync(r.Title, r.Content, userId, name, wc, r.IsPublic, r.EssayType, r.Rubric, r.RubricName);
        if (essay.IsPublic)
        {
            var essayId = essay.Id;
            _ = Task.Run(async () =>
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var aiService = scope.ServiceProvider.GetRequiredService<AiService>();
                    await aiService.AnalyzeEssayAsync(essayId, "pt-BR");
                }
                catch (Exception ex) { Console.WriteLine($"[AI Background] Error analyzing essay {essayId}: {ex.Message}"); }
            });
        }
        return essay;
    }

    public async Task<Essay?> UpdateAsync(string id, string userId, UpdateEssayRequest r)
    {
        var e = await _essayRepo.GetByIdAsync(id);
        if (e == null) return null;
        if (e.Essay.AuthorId != userId) throw new UnauthorizedAccessException("FORBIDDEN_ACCESS");
        int? wc = r.Content != null ? r.Content.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length : null;
        return await _essayRepo.UpdateAsync(id, r.Title, r.Content, wc, r.IsPublic, r.EssayType, null, r.Rubric, r.RubricName);
    }

    public async Task DeleteAsync(string id, string userId)
    {
        var e = await _essayRepo.GetByIdAsync(id);
        if (e == null) throw new KeyNotFoundException("ESSAY_NOT_FOUND");
        if (e.Essay.AuthorId != userId) throw new UnauthorizedAccessException("FORBIDDEN_ACCESS");
        await _unitOfWork.BeginTransactionAsync();
        try
        {
            await _reviewRepo.DeleteByEssayIdAsync(id);
            await _likeRepo.DeleteByEssayIdAsync(id);
            await _essayRepo.DeleteAsync(id);
            await _unitOfWork.CommitTransactionAsync();
        }
        catch { await _unitOfWork.RollbackTransactionAsync(); throw; }
    }
}
