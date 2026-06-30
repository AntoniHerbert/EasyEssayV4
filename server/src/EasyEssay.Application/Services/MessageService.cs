using EasyEssay.Application.Common;
using EasyEssay.Application.Interfaces;
using EasyEssay.Domain.Entities;

namespace EasyEssay.Application.Services;

public class MessageService
{
    private readonly IMessageRepository _messageRepo;
    private readonly INotificationService _notificationService;

    public MessageService(IMessageRepository messageRepo, INotificationService notificationService)
    {
        _messageRepo = messageRepo;
        _notificationService = notificationService;
    }

    public async Task<List<UserMessage>> GetUserMessagesAsync(string targetUserId, string requestingUserId, bool unreadOnly)
    {
        if (targetUserId != requestingUserId)
            throw new UnauthorizedAccessException("FORBIDDEN_ACCESS");

        var messages = await _messageRepo.GetUserMessagesAsync(targetUserId, unreadOnly);
        foreach (var msg in messages)
            msg.Message = EncryptionHelper.Decrypt(msg.Message);
        return messages;
    }

    public async Task<UserMessage> SendMessageAsync(string fromUserId, string toUserId, string message, string? type, string? relatedEssayId)
    {
        if (toUserId == fromUserId)
            throw new InvalidOperationException("CANNOT_SEND_TO_SELF");

        var originalContent = message;
        var encrypted = EncryptionHelper.Encrypt(message);

        var msg = await _messageRepo.CreateAsync(fromUserId, toUserId, encrypted, type ?? "text", relatedEssayId);
        msg.Message = originalContent; // Return decrypted to sender

        _ = Task.Run(async () =>
        {
            try { await _notificationService.NotifyNewMessageAsync(toUserId, msg); }
            catch { /* log and swallow */ }
        });

        return msg;
    }

    public async Task<UserMessage?> MarkAsReadAsync(string messageId, string requestingUserId)
    {
        var message = await _messageRepo.GetByIdAsync(messageId);
        if (message == null) throw new KeyNotFoundException("MESSAGE_NOT_FOUND");
        if (message.ToUserId != requestingUserId) throw new UnauthorizedAccessException("FORBIDDEN_ACCESS");

        if (message.IsRead)
        {
            message.Message = EncryptionHelper.Decrypt(message.Message);
            return message;
        }

        var updated = await _messageRepo.MarkAsReadAsync(messageId);
        if (updated != null) updated.Message = EncryptionHelper.Decrypt(updated.Message);
        return updated;
    }
}
