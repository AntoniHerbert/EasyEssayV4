using EasyEssay.Application.DTOs;
using EasyEssay.Application.Interfaces;
using EasyEssay.Domain.Entities;
using EasyEssay.Domain.Enums;
using System.Text.Json;

namespace EasyEssay.Application.Services;

public class ExploreService
{
    private readonly IExploreRepository _repo;
    private readonly IUnitOfWork _unitOfWork;

    public ExploreService(IExploreRepository repo, IUnitOfWork unitOfWork)
    { _repo = repo; _unitOfWork = unitOfWork; }

    public async Task<(List<object> Items, string? NextCursor)> GetFeedAsync(string? userId, string? itemType, string? authorId, int limit, string? cursorStr, string? searchQuery)
    {
        if (limit == 0) limit = 20;
        DateTimeOffset? cursor = null;
        if (!string.IsNullOrEmpty(cursorStr) && DateTimeOffset.TryParse(cursorStr, out var p)) cursor = p;

        ExploreContentType? type = null;
        if (itemType != null && Enum.TryParse<ExploreContentType>(NormalizeSnakeCase(itemType), true, out var t)) type = t;

        var (items, nextCursor) = await _repo.GetItemsAsync(type, authorId, limit, cursor, searchQuery);
        var enriched = await EnrichAsync(items, userId);
        return (enriched, nextCursor);
    }

    public async Task<List<object>> GetSavedItemsAsync(string userId)
    {
        var saves = await _repo.GetUserSavesAsync(userId);
        if (saves.Count == 0) return new();
        var items = await _repo.GetItemsByIdsAsync(saves.Select(s => s.ExploreItemId).ToList());
        return await EnrichAsync(items, userId);
    }

    public async Task<object?> GetItemAsync(string id, string? userId)
    {
        var item = await _repo.GetItemAsync(id);
        if (item == null) return null;
        var isLiked = userId != null && await _repo.HasLikedAsync(id, userId);
        var isSaved = userId != null && await _repo.HasSavedAsync(id, userId);
        return new { item.Id, item.Type, item.Title, item.Subtitle, item.AuthorId, item.AuthorName, item.Payload, item.LikesCount, item.SavesCount, item.IsFeatured, item.CreatedAt, item.Language, isLiked, isSaved };
    }

    public async Task<ExploreItem> CreateItemAsync(string authorId, string authorName, CreateExploreItemRequest r)
    {
        if (!Enum.TryParse<ExploreContentType>(NormalizeSnakeCase(r.Type), true, out var type))
            throw new ArgumentException("Invalid type");
        JsonDocument? payload = r.Payload != null ? JsonDocument.Parse(JsonSerializer.Serialize(r.Payload)) : null;
        return await _repo.CreateItemAsync(authorId, authorName, type, r.Title, r.Subtitle, payload, r.Language);
    }

    public async Task DeleteItemAsync(string id, string userId)
    {
        var item = await _repo.GetItemAsync(id);
        if (item == null) throw new KeyNotFoundException("NOT_FOUND");
        if (item.AuthorId != userId) throw new UnauthorizedAccessException("UNAUTHORIZED");
        await _repo.DeleteItemAsync(id);
    }

    public async Task<bool> ToggleLikeAsync(string itemId, string userId)
    {
        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var isLiked = await _repo.HasLikedAsync(itemId, userId);
            if (isLiked) { await _repo.RemoveLikeAsync(itemId, userId); await _repo.UpdateCountsAsync(itemId, -1, 0); }
            else { await _repo.AddLikeAsync(itemId, userId); await _repo.UpdateCountsAsync(itemId, 1, 0); }
            await _unitOfWork.CommitTransactionAsync();
            return !isLiked;
        }
        catch { await _unitOfWork.RollbackTransactionAsync(); throw; }
    }

    public async Task<bool> ToggleSaveAsync(string itemId, string userId)
    {
        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var isSaved = await _repo.HasSavedAsync(itemId, userId);
            if (isSaved) { await _repo.RemoveSaveAsync(itemId, userId); await _repo.UpdateCountsAsync(itemId, 0, -1); }
            else { await _repo.AddSaveAsync(itemId, userId); await _repo.UpdateCountsAsync(itemId, 0, 1); }
            await _unitOfWork.CommitTransactionAsync();
            return !isSaved;
        }
        catch { await _unitOfWork.RollbackTransactionAsync(); throw; }
    }

    private async Task<List<object>> EnrichAsync(List<ExploreItem> items, string? userId)
    {
        if (items.Count == 0 || string.IsNullOrEmpty(userId))
            return items.Select(i => (object)new { i.Id, i.Type, i.Title, i.Subtitle, i.AuthorId, i.AuthorName, i.Payload, i.LikesCount, i.SavesCount, i.IsFeatured, i.CreatedAt, i.Language, isLiked = false, isSaved = false }).ToList();

        var ids = items.Select(i => i.Id).ToList();
        var liked = await _repo.GetUserLikesForItemsAsync(userId, ids);
        var saved = await _repo.GetUserSavesForItemsAsync(userId, ids);
        return items.Select(i => (object)new { i.Id, i.Type, i.Title, i.Subtitle, i.AuthorId, i.AuthorName, i.Payload, i.LikesCount, i.SavesCount, i.IsFeatured, i.CreatedAt, i.Language, isLiked = liked.GetValueOrDefault(i.Id), isSaved = saved.GetValueOrDefault(i.Id) }).ToList();
    }

    private static string NormalizeSnakeCase(string s) =>
        string.Join("", s.Split('_').Select(w => w.Length > 0 ? char.ToUpper(w[0]) + w[1..] : w));
}
