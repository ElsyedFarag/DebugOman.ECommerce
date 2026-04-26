using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using System.Security.Claims;

namespace DebugOman.Application.Hubs
{
    [Authorize]
    public class NotificationHub : Hub
    {
        private readonly ILogger<NotificationHub> _logger;
        private static readonly Dictionary<string, UserConnection> _userConnections = new();

        public NotificationHub(ILogger<NotificationHub> logger)
        {
            _logger = logger;
        }

        public override async Task OnConnectedAsync()
        {
            var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userName = Context.User?.Identity?.Name ?? "Unknown";

            if (!string.IsNullOrEmpty(userId))
            {
                _userConnections[userId] = new UserConnection
                {
                    ConnectionId = Context.ConnectionId,
                    UserId = userId,
                    UserName = userName,
                    ConnectedAt = DateTime.UtcNow
                };

                await Groups.AddToGroupAsync(Context.ConnectionId, userId);

                _logger.LogInformation("User {UserName} connected with connection ID: {ConnectionId}",
                    userName, Context.ConnectionId);

                // إرسال إشعار للمستخدم بتأكيد الاتصال
                await Clients.Caller.SendAsync("Connected", new
                {
                    Message = "Connected to notification hub",
                    Timestamp = DateTime.UtcNow,
                    ConnectionId = Context.ConnectionId
                });
            }

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!string.IsNullOrEmpty(userId))
            {
                _userConnections.Remove(userId);
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, userId);

                _logger.LogInformation("User {UserId} disconnected. Connection ID: {ConnectionId}",
                    userId, Context.ConnectionId);
            }

            await base.OnDisconnectedAsync(exception);
        }

        public async Task Ping()
        {
            await Clients.Caller.SendAsync("Pong", DateTime.UtcNow);
        }

        [Authorize(Roles = "Admin")]
        public async Task GetOnlineUsers()
        {
            var onlineUsers = _userConnections.Values
                .Select(u => new { u.UserId, u.UserName, u.ConnectedAt })
                .ToList();

            await Clients.Caller.SendAsync("OnlineUsers", onlineUsers);
        }

        public async Task SendToUser(string userId, string title, string message)
        {
            if (_userConnections.ContainsKey(userId))
            {
                await Clients.User(userId).SendAsync("ReceiveNotification", new
                {
                    Id = Guid.NewGuid().ToString(),
                    Title = title,
                    Message = message,
                    Type = "info",
                    Timestamp = DateTime.UtcNow
                });
            }
        }
    }

    public class UserConnection
    {
        public string ConnectionId { get; set; } = string.Empty;
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public DateTime ConnectedAt { get; set; }
    }
}