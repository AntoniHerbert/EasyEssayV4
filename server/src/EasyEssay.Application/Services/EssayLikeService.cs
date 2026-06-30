using EasyEssay.Application.DTOs;
using EasyEssay.Application.Interfaces;

namespace EasyEssay.Application.Services;

public class EssayLikeService
{
    private readonly IEssayLikeRepository _likeRepo;
    private readonly IEssayRepository _essayRepo;

    public EssayLikeService(IEssayLikeRepository likeRepo, IEssayRepository essayRepo)
    { _likeRepo = likeRepo; _essayRepo = essayRepo; }

    public async Task<EssayLikeResponse> GetLikesAsync(string essayId, string? userId)
    {
        var count = await _likeRepo.CountAsync(essayId);
        var isLiked = userId != null && await _likeRepo.ExistsAsync(essayId, userId);
        return new EssayLikeResponse(count, isLiked);
    }

    public async Task<EssayLikeResponse> ToggleLikeAsync(string essayId, string userId)
    {
        var essay = await _essayRepo.GetByIdAsync(essayId);
        if (essay == null) throw new KeyNotFoundException("ESSAY_NOT_FOUND");
        if (essay.Essay.AuthorId == userId) throw new InvalidOperationException("CANNOT_LIKE_OWN_ESSAY");
        if (!essay.Essay.IsPublic && essay.CommunityId == null)
            throw new UnauthorizedAccessException("FORBIDDEN_ACCESS");

        var isLiked = await _likeRepo.ExistsAsync(essayId, userId);
        if (isLiked) await _likeRepo.DeleteAsync(essayId, userId);
        else await _likeRepo.CreateAsync(essayId, userId);
        return await GetLikesAsync(essayId, userId);
    }
}
