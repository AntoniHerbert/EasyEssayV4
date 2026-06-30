using EasyEssay.Application.DTOs;
using EasyEssay.Application.Interfaces;
using System.Text;
using System.Text.Json;

namespace EasyEssay.Application.Services;

public class ProfileService
{
    private readonly IProfileRepository _profileRepo;

    public ProfileService(IProfileRepository profileRepo) => _profileRepo = profileRepo;

    public async Task<ProfileResponse?> GetByUserIdAsync(string userId)
    {
        var result = await _profileRepo.GetWithAuthByUserIdAsync(userId);
        if (result == null) return null;
        var (p, username) = result.Value;
        return new ProfileResponse(p.Id, p.UserId, p.DisplayName, p.Bio, p.Avatar,
            p.TotalEssays, p.TotalWords, p.AverageScore, p.Streak, p.Level,
            p.Experience, p.JoinedAt, p.LastActiveAt, username);
    }

    public async Task<ProfileResponse> CreateAsync(string userId, CreateProfileRequest request)
    {
        var existing = await _profileRepo.GetByUserIdAsync(userId);
        if (existing != null) throw new InvalidOperationException("PROFILE_ALREADY_EXISTS");

        var p = await _profileRepo.CreateAsync(userId, request.DisplayName, request.Bio, request.Avatar);
        return new ProfileResponse(p.Id, p.UserId, p.DisplayName, p.Bio, p.Avatar,
            p.TotalEssays, p.TotalWords, p.AverageScore, p.Streak, p.Level,
            p.Experience, p.JoinedAt, p.LastActiveAt, null);
    }

    public async Task<ProfileResponse?> UpdateAsync(string targetUserId, string requestingUserId, UpdateProfileRequest request)
    {
        if (targetUserId != requestingUserId) throw new UnauthorizedAccessException("FORBIDDEN_ACCESS");
        var p = await _profileRepo.UpdateAsync(targetUserId, request.DisplayName, request.Bio, request.Avatar);
        if (p == null) return null;
        return new ProfileResponse(p.Id, p.UserId, p.DisplayName, p.Bio, p.Avatar,
            p.TotalEssays, p.TotalWords, p.AverageScore, p.Streak, p.Level,
            p.Experience, p.JoinedAt, p.LastActiveAt, null);
    }

    public async Task<(List<ProfileResponse> Profiles, string? NextCursor)> GetAllAsync(string? cursorStr, string? searchQuery)
    {
        int? cursorEssays = null;
        string? cursorId = null;

        if (!string.IsNullOrEmpty(cursorStr))
        {
            try
            {
                var decoded = Convert.FromBase64String(cursorStr);
                var json = JsonDocument.Parse(decoded);
                cursorEssays = json.RootElement.GetProperty("totalEssays").GetInt32();
                cursorId = json.RootElement.GetProperty("id").GetString();
            }
            catch { /* ignore invalid cursor */ }
        }

        var limit = 20;
        var safe = searchQuery?.Trim();
        if (safe != null && safe.Length > 50) safe = safe[..50];

        var results = await _profileRepo.GetAllAsync(limit, cursorEssays, cursorId, safe);
        var profiles = results.Select(r =>
        {
            var (p, username) = r;
            return new ProfileResponse(p.Id, p.UserId, p.DisplayName, p.Bio, p.Avatar,
                p.TotalEssays, p.TotalWords, p.AverageScore, p.Streak, p.Level,
                p.Experience, p.JoinedAt, p.LastActiveAt, username);
        }).ToList();

        string? nextCursor = null;
        if (profiles.Count == limit)
        {
            var last = profiles[^1];
            var cursorData = JsonSerializer.Serialize(new { totalEssays = last.TotalEssays, id = last.Id });
            nextCursor = Convert.ToBase64String(Encoding.UTF8.GetBytes(cursorData));
        }

        return (profiles, nextCursor);
    }
}
