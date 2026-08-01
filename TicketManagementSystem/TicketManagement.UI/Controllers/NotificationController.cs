using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TicketManagement.Data.UnitOfWork;
using TicketManagement.Models.Entities;

namespace TicketManagement.UI.Controllers
{
    /// <summary>
    /// Bildirim Controller'ı
    /// Kullanıcı bildirimlerini yönetir
    /// </summary>
    [Authorize]
    public class NotificationController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<NotificationController> _logger;

        public NotificationController(
            IUnitOfWork unitOfWork,
            UserManager<User> userManager,
            ILogger<NotificationController> logger)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _logger = logger;
        }

        /// <summary>
        /// Tüm bildirimleri görüntüle sayfası
        /// </summary>
        public async Task<IActionResult> Index()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                _logger.LogInformation("🔔 Loading notifications for user {UserId}", currentUser.Id);

                // Gerçek veritabanından bildirimleri al
                var notifications = await _unitOfWork.NotificationRepository
                    .GetWhere(n => n.UserId == currentUser.Id && n.IsActive)
                    .OrderByDescending(n => n.CreatedAt)
                    .Take(50)
                    .ToListAsync();

                ViewBag.UnreadCount = notifications.Count(n => !n.IsRead);
                ViewBag.TotalCount = notifications.Count;
                ViewBag.CurrentUser = currentUser;

                return View(notifications);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error loading notifications for user {UserId}", currentUser.Id);
                TempData["ErrorMessage"] = "Bildirimler yüklenirken hata oluştu.";
                return RedirectToAction("Index", "Dashboard");
            }
        }

        /// <summary>
        /// Bildirimi okundu olarak işaretle
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> MarkAsRead([FromBody] MarkAsReadRequest request)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Json(new { success = false, message = "Kullanıcı bulunamadı." });
            }

            try
            {
                _logger.LogInformation("📖 Marking notification {NotificationId} as read for user {UserId}", 
                    request.Id, currentUser.Id);

                var notification = await _unitOfWork.NotificationRepository
                    .GetByIdAsync(request.Id);

                if (notification == null || notification.UserId != currentUser.Id)
                {
                    return Json(new { success = false, message = "Bildirim bulunamadı." });
                }

                notification.IsRead = true;
                notification.ReadAt = DateTime.Now;
                
                _unitOfWork.NotificationRepository.Update(notification);
                await _unitOfWork.SaveChangesAsync();
                
                return Json(new { success = true, message = "Bildirim okundu olarak işaretlendi." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error marking notification as read: {NotificationId}", request?.Id);
                return Json(new { success = false, message = "Bildirim güncellenirken hata oluştu." });
            }
        }

        /// <summary>
        /// Tüm bildirimleri okundu olarak işaretle
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> MarkAllAsRead()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Json(new { success = false, message = "Kullanıcı bulunamadı." });
            }

            try
            {
                _logger.LogInformation("📚 Marking all notifications as read for user {UserId}", currentUser.Id);

                // Kullanıcının okunmamış bildirimlerini bul
                var unreadNotifications = await _unitOfWork.NotificationRepository
                    .GetWhere(n => n.UserId == currentUser.Id && n.IsActive && !n.IsRead)
                    .ToListAsync();

                if (unreadNotifications.Any())
                {
                    var now = DateTime.Now;
                    
                    // Tüm bildirimleri okundu olarak işaretle
                    foreach (var notification in unreadNotifications)
                    {
                        notification.IsRead = true;
                        notification.ReadAt = now;
                        _unitOfWork.NotificationRepository.Update(notification);
                    }

                    var updatedCount = await _unitOfWork.SaveChangesAsync();
                    
                    _logger.LogInformation("✅ Marked {Count} notifications as read for user {UserId}", 
                        updatedCount, currentUser.Id);

                    return Json(new { 
                        success = true, 
                        message = $"{unreadNotifications.Count} bildirim okundu olarak işaretlendi.",
                        updatedCount = unreadNotifications.Count
                    });
                }
                else
                {
                    return Json(new { 
                        success = true, 
                        message = "Okunmamış bildirim bulunamadı.",
                        updatedCount = 0
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error marking all notifications as read for user {UserId}", currentUser.Id);
                return Json(new { success = false, message = "Bildirimler güncellenirken hata oluştu." });
            }
        }

        /// <summary>
        /// Bildirimi sil
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Delete(int notificationId)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Json(new { success = false, message = "Kullanıcı bulunamadı." });
            }

            try
            {
                _logger.LogInformation("🗑️ Deleting notification {NotificationId} for user {UserId}", 
                    notificationId, currentUser.Id);

                // Bildirimin kullanıcıya ait olduğunu kontrol et
                var notification = await _unitOfWork.NotificationRepository.GetByIdAsync(notificationId);
                
                if (notification == null || notification.UserId != currentUser.Id)
                {
                    return Json(new { success = false, message = "Bildirim bulunamadı." });
                }

                // Veritabanından kalıcı olarak sil
                await _unitOfWork.NotificationRepository.DeleteByIdAsync(notificationId);
                var result = await _unitOfWork.CommitAsync();
                
                _logger.LogInformation("✅ Successfully deleted notification {NotificationId}, {Result} rows affected", 
                    notificationId, result);
                
                return Json(new { success = true, message = "Bildirim başarıyla silindi." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error deleting notification: {NotificationId}", notificationId);
                return Json(new { success = false, message = "Bildirim silinirken hata oluştu." });
            }
        }

        /// <summary>
        /// Seçili bildirimleri toplu sil
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> DeleteSelected(List<int> notificationIds)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Json(new { success = false, message = "Kullanıcı bulunamadı." });
            }

            if (notificationIds == null || !notificationIds.Any())
            {
                return Json(new { success = false, message = "Silinecek bildirim seçilmedi." });
            }

            try
            {
                _logger.LogInformation("🗑️ Bulk deleting {Count} notifications for user {UserId}", 
                    notificationIds.Count, currentUser.Id);

                // Kullanıcının bildirimlerini kontrol et ve sil
                var notificationsToDelete = await _unitOfWork.NotificationRepository
                    .GetWhere(n => notificationIds.Contains(n.NotificationId) && n.UserId == currentUser.Id)
                    .ToListAsync();

                if (notificationsToDelete.Count == 0)
                {
                    return Json(new { success = false, message = "Silinecek bildirim bulunamadı." });
                }

                foreach (var notification in notificationsToDelete)
                {
                    await _unitOfWork.NotificationRepository.DeleteByIdAsync(notification.NotificationId);
                }

                var result = await _unitOfWork.CommitAsync();
                var deletedCount = notificationsToDelete.Count;
                
                _logger.LogInformation("✅ Successfully deleted {Count} notifications, {Result} rows affected", 
                    deletedCount, result);
                
                return Json(new { 
                    success = true, 
                    message = $"{deletedCount} bildirim başarıyla silindi.",
                    deletedCount = deletedCount
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error bulk deleting notifications for user {UserId}", currentUser.Id);
                return Json(new { success = false, message = "Bildirimler silinirken hata oluştu." });
            }
        }

        /// <summary>
        /// AJAX ile bildirim listesi getir (ReadAt sütununa göre okunmuş/okunmamış ayrımı)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetNotifications(int page = 1, int pageSize = 10)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Json(new { success = false, message = "Kullanıcı bulunamadı." });
            }

            try
            {
                // TÜM aktif bildirimleri getir (ReadAt sütununa göre okunmuş/okunmamış ayrımı yapılacak)
                var notifications = await _unitOfWork.NotificationRepository
                    .GetWhere(n => n.UserId == currentUser.Id && n.IsActive)
                    .OrderByDescending(n => n.CreatedAt)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                var totalCount = await _unitOfWork.NotificationRepository
                    .GetWhere(n => n.UserId == currentUser.Id && n.IsActive)
                    .CountAsync();

                return Json(new
                {
                    success = true,
                    notifications = notifications.Select(n => new
                    {
                        id = n.NotificationId,
                        title = n.Title,
                        message = n.Message,
                        isRead = n.ReadAt.HasValue,  // ReadAt varsa okunmuş
                        readAt = n.ReadAt?.ToString("dd.MM.yyyy HH:mm"),
                        createdAt = n.CreatedAt.ToString("dd.MM.yyyy HH:mm"),
                        type = n.NotificationType.ToLower(),
                        actionUrl = n.Link
                    }),
                    hasMore = totalCount > page * pageSize,
                    totalCount = totalCount,
                    unreadCount = notifications.Count(n => !n.ReadAt.HasValue)  // ReadAt yoksa okunmamış
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error getting notifications for user {UserId}", currentUser.Id);
                return Json(new { success = false, message = "Bildirimler alınırken hata oluştu." });
            }
        }

        /// <summary>
        /// TEST: Tüm test bildirimlerini kalıcı olarak sil
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ClearAllTestNotifications()
        {
            try
            {
                _logger.LogWarning("🧹 CLEARING ALL TEST NOTIFICATIONS");
                
                // Test bildirimleri ve sample bildirimlerini sil
                var testNotifications = await _unitOfWork.NotificationRepository
                    .GetWhere(n => n.NotificationType.ToLower().Contains("test") || 
                                  n.Title.Contains("Test") || 
                                  n.Message.Contains("test") ||
                                  n.Title.Contains("Yeni Talep Atandı") ||
                                  n.Title.Contains("Talep Durumu Güncellendi") ||
                                  n.Title.Contains("Yeni Not Eklendi") ||
                                  n.Title.Contains("Talep Süresi Doldu") ||
                                  n.Title.Contains("Sistem Bakımı") ||
                                  n.Message.Contains("Bakım Talebi") ||
                                  n.Message.Contains("22:00-06:00"))
                    .ToListAsync();

                _logger.LogWarning("🧹 Found {Count} test notifications to delete", testNotifications.Count);

                foreach (var notification in testNotifications)
                {
                    await _unitOfWork.NotificationRepository.DeleteByIdAsync(notification.NotificationId);
                }

                var result = await _unitOfWork.CommitAsync();
                
                _logger.LogWarning("🧹 Deleted {Count} test notifications, {Result} rows affected", 
                    testNotifications.Count, result);

                return Json(new { 
                    success = true, 
                    message = $"{testNotifications.Count} test bildirimi kalıcı olarak silindi.",
                    deletedCount = testNotifications.Count
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error clearing test notifications");
                return Json(new { success = false, message = "Test bildirimleri silinirken hata oluştu." });
            }
        }
    }

    /// <summary>
    /// Bildirim okundu işaretleme için request model
    /// </summary>
    public class MarkAsReadRequest
    {
        public int Id { get; set; }
    }
}
