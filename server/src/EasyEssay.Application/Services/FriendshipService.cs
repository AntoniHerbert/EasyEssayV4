using EasyEssay.Application.Interfaces;
using EasyEssay.Domain.Entities;

namespace EasyEssay.Application.Services;

public class FriendshipService
{
    private readonly IFriendshipRepository _friendshipRepo;
    private readonly IProfileRepository _profileRepo;
    private readonly INotificationService _notificationService;

    public FriendshipService(IFriendshipRepository friendshipRepo, IProfileRepository profileRepo, INotificationService notificationService)
    {
        _friendshipRepo = friendshipRepo;
        _profileRepo = profileRepo;
        _notificationService = notificationService;
    }

    public async Task<List<Friendship>> GetFriendshipsAsync(string targetUserId, string requestingUserId, string? status)
    {
        if (targetUserId != requestingUserId)
            throw new UnauthorizedAccessException("FORBIDDEN_ACCESS");
        return await _friendshipRepo.GetFriendshipsAsync(targetUserId, status);
    }

    public async Task<Friendship> CreateFriendRequestAsync(string requesterId, string addresseeId)
    {
        if (addresseeId == requesterId)
            throw new InvalidOperationException("CANNOT_ADD_SELF");

        var existing = await _friendshipRepo.GetFriendshipsAsync(requesterId, null);
        if (existing.Any(f => f.AddresseeId == addresseeId || f.RequesterId == addresseeId))
            throw new InvalidOperationException("FRIENDSHIP_ALREADY_EXISTS");

        var friendship = await _friendshipRepo.CreateAsync(requesterId, addresseeId);

        _ = Task.Run(async () =>
        {
            try
            {
                var profile = await _profileRepo.GetWithAuthByUserIdAsync(requesterId);
                var name = profile?.Profile.DisplayName ?? "Someone";
                await _notificationService.NotifyFriendRequestAsync(addresseeId, name);
            }
            catch { /* swallow */ }
        });

        return friendship;
    }

    public async Task<Friendship?> UpdateFriendshipStatusAsync(string friendshipId, string userId, string status)
    {
        var userFriendships = await _friendshipRepo.GetFriendshipsAsync(userId, null);
        var friendship = userFriendships.FirstOrDefault(f => f.Id == friendshipId)
            ?? userFriendships.FirstOrDefault(f => (f.RequesterId == friendshipId || f.AddresseeId == friendshipId) && f.Status == "pending");

        if (friendship == null)
            throw new KeyNotFoundException("FRIENDSHIP_NOT_FOUND");
        if (friendship.AddresseeId != userId && friendship.RequesterId != userId)
            throw new UnauthorizedAccessException("FORBIDDEN_UPDATE");

        if (status == "rejected")
        {
            await _friendshipRepo.DeleteAsync(friendship.Id);
            friendship.Status = "rejected";
            return friendship;
        }

        var updated = await _friendshipRepo.UpdateAsync(friendship.Id, status);

        if (status == "accepted")
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    var profile = await _profileRepo.GetWithAuthByUserIdAsync(userId);
                    var name = profile?.Profile.DisplayName ?? "Someone";
                    await _notificationService.NotifyFriendRequestAcceptedAsync(friendship.RequesterId, name);
                }
                catch { /* swallow */ }
            });
        }

        return updated;
    }
}
