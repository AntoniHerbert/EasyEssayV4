using EasyEssay.Domain.Entities;
using EasyEssay.Domain.Enums;
using System.Text.Json;

namespace EasyEssay.Application.Interfaces;

public interface IExploreRepository
{
    Task<(List<ExploreItem> Items, string? NextCursor)> GetItemsAsync(ExploreContentType? type, string? authorId, int limit, DateTimeOffset? cursor, string? searchQuery);
    Task<List<ExploreItem>> GetItemsByIdsAsync(List<string> ids);
    Task<ExploreItem?> GetItemAsync(string id);
    Task<ExploreItem> CreateItemAsync(string authorId, string authorName, ExploreContentType type, string title, string? subtitle, JsonDocument? payload, string? language);
    Task DeleteItemAsync(string id);
    Task UpdateCountsAsync(string itemId, int likesDelta, int savesDelta);

    Task<bool> HasLikedAsync(string itemId, string userId);
    Task<Dictionary<string, bool>> GetUserLikesForItemsAsync(string userId, List<string> itemIds);
    Task AddLikeAsync(string itemId, string userId);
    Task RemoveLikeAsync(string itemId, string userId);

    Task<List<ExploreSave>> GetUserSavesAsync(string userId);
    Task<bool> HasSavedAsync(string itemId, string userId);
    Task<Dictionary<string, bool>> GetUserSavesForItemsAsync(string userId, List<string> itemIds);
    Task AddSaveAsync(string itemId, string userId);
    Task RemoveSaveAsync(string itemId, string userId);
}
