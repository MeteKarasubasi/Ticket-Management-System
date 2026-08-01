using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace TicketManagement.UI.Hubs
{
    /// <summary>
    /// SignalR Hub - Real-time bildirim sistemi
    /// Talep not ekleme, statü değişiklikleri için kullanılır
    /// </summary>
    [Authorize]
    public class NotificationHub : Hub
    {
        private readonly ILogger<NotificationHub> _logger;

        public NotificationHub(ILogger<NotificationHub> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// İstemci bağlandığında çalışır
        /// </summary>
        /// <returns></returns>
        public override async Task OnConnectedAsync()
        {
            var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userName = Context.User?.Identity?.Name;

            if (!string.IsNullOrEmpty(userId))
            {
                // Kullanıcıyı kendi grubuna ekle
                await Groups.AddToGroupAsync(Context.ConnectionId, $"User_{userId}");

                // Kullanıcı rolünü al
                var userRole = Context.User?.FindFirst(ClaimTypes.Role)?.Value ?? 
                              Context.User?.FindFirst("UserRole")?.Value ??
                              "Standard";

                // Rol bazlı gruplara ekle
                if (userRole == "Admin")
                {
                    await Groups.AddToGroupAsync(Context.ConnectionId, "Admins");
                    await Groups.AddToGroupAsync(Context.ConnectionId, "Yetkili"); // Admin'ler yetkili bildirimleri de alsın
                }
                else if (userRole == "Yetkili")
                {
                    await Groups.AddToGroupAsync(Context.ConnectionId, "Yetkili");
                }

                // Tüm kullanıcılar grubuna ekle
                await Groups.AddToGroupAsync(Context.ConnectionId, "AllUsers");

                _logger.LogInformation($"Kullanıcı bağlandı: {userName} (ID: {userId}, Role: {userRole})");
            }

            await base.OnConnectedAsync();
        }

        /// <summary>
        /// İstemci bağlantısı kesildiğinde çalışır
        /// </summary>
        /// <param name="exception"></param>
        /// <returns></returns>
        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userName = Context.User?.Identity?.Name;

            _logger.LogInformation($"Kullanıcı bağlantısı kesildi: {userName} (ID: {userId})");

            await base.OnDisconnectedAsync(exception);
        }

        /// <summary>
        /// Belirli bir kullanıcıya özel mesaj gönderme
        /// </summary>
        /// <param name="targetUserId">Hedef kullanıcı ID</param>
        /// <param name="message">Mesaj</param>
        /// <returns></returns>
        public async Task SendPrivateMessage(string targetUserId, string message)
        {
            var senderName = Context.User?.Identity?.Name ?? "Bilinmeyen";
            
            await Clients.Group($"User_{targetUserId}").SendAsync("ReceivePrivateMessage", senderName, message);
            
            _logger.LogInformation($"Özel mesaj gönderildi: {senderName} -> User_{targetUserId}");
        }

        /// <summary>
        /// Tüm kullanıcılara genel bildirim gönderme
        /// </summary>
        /// <param name="message">Bildirim mesajı</param>
        /// <returns></returns>
        public async Task SendBroadcastNotification(string message)
        {
            var senderName = Context.User?.Identity?.Name ?? "Sistem";
            
            await Clients.Group("AllUsers").SendAsync("ReceiveBroadcastNotification", senderName, message);
            
            _logger.LogInformation($"Genel bildirim gönderildi: {senderName}");
        }

        /// <summary>
        /// İstemci tarafından bildirim durumu güncelleme
        /// </summary>
        /// <param name="notificationId">Bildirim ID'si</param>
        /// <param name="isRead">Okundu mu?</param>
        /// <returns></returns>
        public async Task MarkNotificationAsRead(int notificationId, bool isRead)
        {
            var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            
            // Bu method daha sonra NotificationService ile entegre edilecek
            _logger.LogInformation($"Bildirim durumu güncellendi: NotificationId={notificationId}, IsRead={isRead}, UserId={userId}");
            
            // İstemciye onay gönder
            await Clients.Caller.SendAsync("NotificationStatusUpdated", notificationId, isRead);
        }

        /// <summary>
        /// Aktif kullanıcı sayısını getir
        /// </summary>
        /// <returns></returns>
        public async Task GetActiveUserCount()
        {
            // Bu bilgiyi cache'den veya veritabanından alabilir
            var activeCount = 0; // Şimdilik static
            
            await Clients.Caller.SendAsync("ReceiveActiveUserCount", activeCount);
        }

        /// <summary>
        /// Kullanıcının online durumunu güncelleme
        /// </summary>
        /// <param name="isOnline">Online mu?</param>
        /// <returns></returns>
        public async Task UpdateUserStatus(bool isOnline)
        {
            var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var userName = Context.User?.Identity?.Name;

            if (!string.IsNullOrEmpty(userId))
            {
                // Online status'u diğer kullanıcılara bildir
                await Clients.Others.SendAsync("UserStatusChanged", userId, userName, isOnline);
                
                _logger.LogInformation($"Kullanıcı durumu güncellendi: {userName} - {(isOnline ? "Online" : "Offline")}");
            }
        }
    }

    /// <summary>
    /// SignalR bildirim türleri
    /// </summary>
    public static class NotificationTypes
    {
        public const string RequestCreated = "RequestCreated";
        public const string RequestStatusChanged = "RequestStatusChanged";
        public const string RequestAssigned = "RequestAssigned";
        public const string RequestCanceled = "RequestCanceled";
        public const string NoteAdded = "NoteAdded";
        public const string NoteDeleted = "NoteDeleted";
        public const string UserMentioned = "UserMentioned";
        public const string SystemMessage = "SystemMessage";
    }

    /// <summary>
    /// SignalR bildirim payload'u
    /// </summary>
    public class NotificationPayload
    {
        public string Type { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public int? RequestId { get; set; }
        public string? RequestTitle { get; set; }
        public string? ActionUrl { get; set; }
        public string? SenderName { get; set; }
        public string? SenderUserId { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public Dictionary<string, object> Data { get; set; } = new();
    }
}
