using System.Collections.Concurrent;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace DayHocTrucTuyen.Models;

[Authorize]
public class ChatHub : Hub
{
    private static readonly ConcurrentDictionary<string, HashSet<string>> OnlineConnections = new();

    private string? CurrentUserId => Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);

    public override async Task OnConnectedAsync()
    {
        var userId = CurrentUserId;
        if (!string.IsNullOrWhiteSpace(userId))
        {
            var connections = OnlineConnections.GetOrAdd(userId, _ => new HashSet<string>());
            bool becameOnline;
            lock (connections)
            {
                becameOnline = connections.Count == 0;
                connections.Add(Context.ConnectionId);
            }

            if (becameOnline)
            {
                await Clients.All.SendAsync("UserOnlineStateChanged", userId, true);
            }
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = CurrentUserId;
        if (!string.IsNullOrWhiteSpace(userId) && OnlineConnections.TryGetValue(userId, out var connections))
        {
            bool becameOffline = false;
            lock (connections)
            {
                connections.Remove(Context.ConnectionId);
                if (connections.Count == 0)
                {
                    OnlineConnections.TryRemove(userId, out _);
                    becameOffline = true;
                }
            }

            if (becameOffline)
            {
                await Clients.All.SendAsync("UserOnlineStateChanged", userId, false);
            }
        }

        await base.OnDisconnectedAsync(exception);
    }

    public async Task SendToUser(string receiverMaNd, string noiDung)
    {
        var senderMaNd = CurrentUserId;
        if (string.IsNullOrWhiteSpace(senderMaNd) || string.IsNullOrWhiteSpace(receiverMaNd) || string.IsNullOrWhiteSpace(noiDung))
            return;

        var timestamp = DateTime.Now.ToString("dd/MM/yyyy HH:mm");

        if (OnlineConnections.TryGetValue(receiverMaNd, out var receiverConns))
        {
            string[] targetIds;
            lock (receiverConns)
            {
                targetIds = receiverConns.ToArray();
            }
            await Clients.Clients(targetIds).SendAsync("ReceiveMessage", senderMaNd, noiDung, timestamp);
        }

        await Clients.Caller.SendAsync("MessageSent", receiverMaNd, noiDung, timestamp);
    }

    public Task<bool> CheckOnline(string maNd)
    {
        if (string.IsNullOrWhiteSpace(maNd))
            return Task.FromResult(false);

        return Task.FromResult(IsUserOnline(maNd));
    }

    public static bool IsUserOnline(string? maNd) =>
        !string.IsNullOrWhiteSpace(maNd) && OnlineConnections.ContainsKey(maNd);
}
