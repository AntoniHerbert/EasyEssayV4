using EasyEssay.Application.Interfaces;
using EasyEssay.Domain.Entities;
using EasyEssay.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EasyEssay.Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly EasyEssayDbContext _db;
    public UserRepository(EasyEssayDbContext db) => _db = db;

    public async Task<User?> GetByIdAsync(string id) => await _db.Users.FindAsync(id);
    public async Task<User?> GetByUsernameAsync(string username) => await _db.Users.FirstOrDefaultAsync(u => u.Username == username);

    public async Task<User> CreateAsync(string username, string passwordHash)
    {
        var user = new User { Username = username, PasswordHash = passwordHash };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return user;
    }
}

public class ProfileRepository : IProfileRepository
{
    private readonly EasyEssayDbContext _db;
    public ProfileRepository(EasyEssayDbContext db) => _db = db;

    public async Task<UserProfile?> GetByUserIdAsync(string userId) => await _db.UserProfiles.FirstOrDefaultAsync(p => p.UserId == userId);

    public async Task<(UserProfile Profile, string Username)?> GetWithAuthByUserIdAsync(string userId)
    {
        var result = await _db.UserProfiles.Where(p => p.UserId == userId)
            .Join(_db.Users, p => p.UserId, u => u.Id, (p, u) => new { Profile = p, u.Username })
            .FirstOrDefaultAsync();
        return result != null ? (result.Profile, result.Username) : null;
    }

    public async Task<List<(UserProfile Profile, string Username)>> GetAllAsync(int limit, int? cursorTotalEssays, string? cursorId, string? searchQuery)
    {
        var query = _db.UserProfiles.Join(_db.Users, p => p.UserId, u => u.Id, (p, u) => new { Profile = p, u.Username }).AsQueryable();
        if (!string.IsNullOrEmpty(searchQuery))
            query = query.Where(x => EF.Functions.ILike(x.Profile.DisplayName, $"%{searchQuery}%") || EF.Functions.ILike(x.Username, $"%{searchQuery}%"));
        if (cursorTotalEssays.HasValue && cursorId != null)
            query = query.Where(x => x.Profile.TotalEssays < cursorTotalEssays || (x.Profile.TotalEssays == cursorTotalEssays && x.Profile.Id.CompareTo(cursorId) > 0));
        var results = await query.OrderByDescending(x => x.Profile.TotalEssays).ThenBy(x => x.Profile.Id).Take(limit).ToListAsync();
        return results.Select(r => (r.Profile, r.Username)).ToList();
    }

    public async Task<UserProfile> CreateAsync(string userId, string displayName, string? bio, string? avatar)
    {
        var profile = new UserProfile { UserId = userId, DisplayName = displayName, Bio = bio, Avatar = avatar };
        _db.UserProfiles.Add(profile);
        await _db.SaveChangesAsync();
        return profile;
    }

    public async Task<UserProfile?> UpdateAsync(string userId, string? displayName, string? bio, string? avatar)
    {
        var p = await _db.UserProfiles.FirstOrDefaultAsync(x => x.UserId == userId);
        if (p == null) return null;
        if (displayName != null) p.DisplayName = displayName;
        if (bio != null) p.Bio = bio;
        if (avatar != null) p.Avatar = avatar;
        p.LastActiveAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync();
        return p;
    }

    public async Task UpdateStatsAsync(string userId, int wordCount, int score)
    {
        var p = await _db.UserProfiles.FirstOrDefaultAsync(x => x.UserId == userId);
        if (p == null) return;
        p.TotalEssays++; p.TotalWords += wordCount; p.AverageScore = score;
        p.LastActiveAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync();
    }

    public async Task<int> GetRankAsync(string userId)
    {
        var p = await _db.UserProfiles.FirstOrDefaultAsync(x => x.UserId == userId);
        if (p == null) return 0;
        return await _db.UserProfiles.CountAsync(x => x.TotalEssays > p.TotalEssays) + 1;
    }
}

public class FriendshipRepository : IFriendshipRepository
{
    private readonly EasyEssayDbContext _db;
    public FriendshipRepository(EasyEssayDbContext db) => _db = db;

    public async Task<List<Friendship>> GetFriendshipsAsync(string userId, string? status)
    {
        var q = _db.Friendships.Where(f => f.RequesterId == userId || f.AddresseeId == userId);
        if (status != null) q = q.Where(f => f.Status == status);
        return await q.OrderByDescending(f => f.CreatedAt).ToListAsync();
    }

    public async Task<Friendship> CreateAsync(string requesterId, string addresseeId)
    {
        var f = new Friendship { RequesterId = requesterId, AddresseeId = addresseeId };
        _db.Friendships.Add(f);
        await _db.SaveChangesAsync();
        return f;
    }

    public async Task<Friendship?> UpdateAsync(string id, string status)
    {
        var f = await _db.Friendships.FindAsync(id);
        if (f == null) return null;
        f.Status = status; f.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync();
        return f;
    }

    public async Task DeleteAsync(string id)
    {
        var f = await _db.Friendships.FindAsync(id);
        if (f != null) { _db.Friendships.Remove(f); await _db.SaveChangesAsync(); }
    }
}

public class MessageRepository : IMessageRepository
{
    private readonly EasyEssayDbContext _db;
    public MessageRepository(EasyEssayDbContext db) => _db = db;

    public async Task<List<UserMessage>> GetUserMessagesAsync(string userId, bool unreadOnly)
    {
        var q = _db.UserMessages.Where(m => m.ToUserId == userId || m.FromUserId == userId);
        if (unreadOnly) q = q.Where(m => !m.IsRead && m.ToUserId == userId);
        return await q.OrderByDescending(m => m.CreatedAt).ToListAsync();
    }

    public async Task<UserMessage?> GetByIdAsync(string id) => await _db.UserMessages.FindAsync(id);

    public async Task<UserMessage> CreateAsync(string fromUserId, string toUserId, string message, string type, string? relatedEssayId)
    {
        var m = new UserMessage { FromUserId = fromUserId, ToUserId = toUserId, Message = message, Type = type, RelatedEssayId = relatedEssayId };
        _db.UserMessages.Add(m);
        await _db.SaveChangesAsync();
        return m;
    }

    public async Task<UserMessage?> MarkAsReadAsync(string id)
    {
        var m = await _db.UserMessages.FindAsync(id);
        if (m == null) return null;
        m.IsRead = true;
        await _db.SaveChangesAsync();
        return m;
    }
}
