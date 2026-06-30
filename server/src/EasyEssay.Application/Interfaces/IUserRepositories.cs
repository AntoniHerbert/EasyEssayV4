using EasyEssay.Domain.Entities;

namespace EasyEssay.Application.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(string id);
    Task<User?> GetByUsernameAsync(string username);
    Task<User> CreateAsync(string username, string passwordHash);
}

public interface IProfileRepository
{
    Task<UserProfile?> GetByUserIdAsync(string userId);
    Task<(UserProfile Profile, string Username)?> GetWithAuthByUserIdAsync(string userId);
    Task<List<(UserProfile Profile, string Username)>> GetAllAsync(int limit, int? cursorTotalEssays, string? cursorId, string? searchQuery);
    Task<UserProfile> CreateAsync(string userId, string displayName, string? bio, string? avatar);
    Task<UserProfile?> UpdateAsync(string userId, string? displayName, string? bio, string? avatar);
    Task UpdateStatsAsync(string userId, int wordCount, int score);
    Task<int> GetRankAsync(string userId);
}

public interface IFriendshipRepository
{
    Task<List<Friendship>> GetFriendshipsAsync(string userId, string? status);
    Task<Friendship> CreateAsync(string requesterId, string addresseeId);
    Task<Friendship?> UpdateAsync(string id, string status);
    Task DeleteAsync(string id);
}

public interface IMessageRepository
{
    Task<List<UserMessage>> GetUserMessagesAsync(string userId, bool unreadOnly);
    Task<UserMessage?> GetByIdAsync(string id);
    Task<UserMessage> CreateAsync(string fromUserId, string toUserId, string message, string type, string? relatedEssayId);
    Task<UserMessage?> MarkAsReadAsync(string id);
}
