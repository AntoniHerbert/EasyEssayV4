using EasyEssay.Domain.Entities;

namespace EasyEssay.Application.Interfaces;

public interface INotificationService
{
    Task NotifyNewMessageAsync(string targetUserId, UserMessage message);
    Task NotifyFriendRequestAsync(string targetUserId, string requesterName);
    Task NotifyFriendRequestAcceptedAsync(string targetUserId, string accepterName);
}

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
    Task BeginTransactionAsync();
    Task CommitTransactionAsync();
    Task RollbackTransactionAsync();
}
