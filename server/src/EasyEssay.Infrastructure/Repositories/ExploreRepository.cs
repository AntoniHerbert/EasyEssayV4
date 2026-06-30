using EasyEssay.Application.Interfaces;
using EasyEssay.Domain.Entities;
using EasyEssay.Domain.Enums;
using EasyEssay.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace EasyEssay.Infrastructure.Repositories;

public class ExploreRepository : IExploreRepository
{
    private readonly EasyEssayDbContext _db;
    public ExploreRepository(EasyEssayDbContext db) => _db = db;

    public async Task<(List<ExploreItem> Items, string? NextCursor)> GetItemsAsync(ExploreContentType? type, string? authorId, int limit, DateTimeOffset? cursor, string? searchQuery)
    {
        var q = _db.ExploreItems.AsQueryable();
        if (type.HasValue) q = q.Where(i => i.Type == type.Value);
        if (authorId != null) q = q.Where(i => i.AuthorId == authorId);
        if (!string.IsNullOrEmpty(searchQuery)) q = q.Where(i => EF.Functions.ILike(i.Title, $"%{searchQuery}%"));
        if (cursor.HasValue) q = q.Where(i => i.CreatedAt < cursor.Value);
        var items = await q.OrderByDescending(i => i.CreatedAt).Take(limit).ToListAsync();
        string? nextCursor = items.Count == limit ? items[^1].CreatedAt.ToString("O") : null;
        return (items, nextCursor);
    }

    public async Task<List<ExploreItem>> GetItemsByIdsAsync(List<string> ids) => await _db.ExploreItems.Where(i => ids.Contains(i.Id)).ToListAsync();
    public async Task<ExploreItem?> GetItemAsync(string id) => await _db.ExploreItems.FindAsync(id);

    public async Task<ExploreItem> CreateItemAsync(string authorId, string authorName, ExploreContentType type, string title, string? subtitle, JsonDocument? payload, string? language)
    {
        var item = new ExploreItem { AuthorId = authorId, AuthorName = authorName, Type = type, Title = title, Subtitle = subtitle, Payload = payload, Language = language ?? "pt" };
        _db.ExploreItems.Add(item); await _db.SaveChangesAsync(); return item;
    }

    public async Task DeleteItemAsync(string id) { var i = await _db.ExploreItems.FindAsync(id); if (i != null) { _db.ExploreItems.Remove(i); await _db.SaveChangesAsync(); } }

    public async Task UpdateCountsAsync(string itemId, int likesDelta, int savesDelta)
    {
        var i = await _db.ExploreItems.FindAsync(itemId);
        if (i != null) { i.LikesCount += likesDelta; i.SavesCount += savesDelta; await _db.SaveChangesAsync(); }
    }

    public async Task<bool> HasLikedAsync(string itemId, string userId) => await _db.ExploreLikes.AnyAsync(l => l.ExploreItemId == itemId && l.UserId == userId);

    public async Task<Dictionary<string, bool>> GetUserLikesForItemsAsync(string userId, List<string> itemIds)
    {
        var liked = await _db.ExploreLikes.Where(l => l.UserId == userId && itemIds.Contains(l.ExploreItemId)).Select(l => l.ExploreItemId).ToListAsync();
        return itemIds.ToDictionary(id => id, id => liked.Contains(id));
    }

    public async Task AddLikeAsync(string itemId, string userId) { _db.ExploreLikes.Add(new ExploreLike { ExploreItemId = itemId, UserId = userId }); await _db.SaveChangesAsync(); }
    public async Task RemoveLikeAsync(string itemId, string userId) { var l = await _db.ExploreLikes.FirstOrDefaultAsync(x => x.ExploreItemId == itemId && x.UserId == userId); if (l != null) { _db.ExploreLikes.Remove(l); await _db.SaveChangesAsync(); } }

    public async Task<List<ExploreSave>> GetUserSavesAsync(string userId) => await _db.ExploreSaves.Where(s => s.UserId == userId).ToListAsync();
    public async Task<bool> HasSavedAsync(string itemId, string userId) => await _db.ExploreSaves.AnyAsync(s => s.ExploreItemId == itemId && s.UserId == userId);

    public async Task<Dictionary<string, bool>> GetUserSavesForItemsAsync(string userId, List<string> itemIds)
    {
        var saved = await _db.ExploreSaves.Where(s => s.UserId == userId && itemIds.Contains(s.ExploreItemId)).Select(s => s.ExploreItemId).ToListAsync();
        return itemIds.ToDictionary(id => id, id => saved.Contains(id));
    }

    public async Task AddSaveAsync(string itemId, string userId) { _db.ExploreSaves.Add(new ExploreSave { ExploreItemId = itemId, UserId = userId }); await _db.SaveChangesAsync(); }
    public async Task RemoveSaveAsync(string itemId, string userId) { var s = await _db.ExploreSaves.FirstOrDefaultAsync(x => x.ExploreItemId == itemId && x.UserId == userId); if (s != null) { _db.ExploreSaves.Remove(s); await _db.SaveChangesAsync(); } }
}
