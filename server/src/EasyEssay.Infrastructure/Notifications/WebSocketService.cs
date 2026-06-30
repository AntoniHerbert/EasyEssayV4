using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using EasyEssay.Application.Interfaces;
using EasyEssay.Domain.Entities;

namespace EasyEssay.Infrastructure.Notifications;

public class WebSocketService : INotificationService
{
    private readonly ConcurrentDictionary<string, List<WebSocket>> _clients = new();

    public async Task HandleWebSocketAsync(WebSocket ws, string userId)
    {
        _clients.AddOrUpdate(userId, _ => new List<WebSocket> { ws }, (_, list) => { lock (list) { list.Add(ws); } return list; });
        try
        {
            var buffer = new byte[1024];
            while (ws.State == WebSocketState.Open)
            {
                var result = await ws.ReceiveAsync(buffer, CancellationToken.None);
                if (result.MessageType == WebSocketMessageType.Close) break;
            }
        }
        finally
        {
            if (_clients.TryGetValue(userId, out var list))
            {
                lock (list) { list.Remove(ws); if (list.Count == 0) _clients.TryRemove(userId, out _); }
            }
            if (ws.State == WebSocketState.Open)
                await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed", CancellationToken.None);
        }
    }

    private async Task EmitAsync(string userId, string eventName, object payload)
    {
        if (!_clients.TryGetValue(userId, out var sockets)) return;
        var message = JsonSerializer.Serialize(new { @event = eventName, payload });
        var bytes = Encoding.UTF8.GetBytes(message);
        List<WebSocket> snapshot;
        lock (sockets) { snapshot = sockets.ToList(); }
        foreach (var ws in snapshot)
        {
            if (ws.State == WebSocketState.Open)
            {
                try { await ws.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None); }
                catch { /* dead socket */ }
            }
        }
    }

    public Task NotifyNewMessageAsync(string targetUserId, UserMessage message) => EmitAsync(targetUserId, "new_message", message);
    public Task NotifyFriendRequestAsync(string targetUserId, string requesterName) => EmitAsync(targetUserId, "friend_request", new { message = $"{requesterName} sent you a friend request!" });
    public Task NotifyFriendRequestAcceptedAsync(string targetUserId, string accepterName) => EmitAsync(targetUserId, "friend_request_accepted", new { message = $"{accepterName} accepted your friend request!", accepterName });
}
