using TicketManagement.Data.UnitOfWork;
using TicketManagement.Models.Entities;
using Microsoft.Extensions.Logging;

namespace TicketManagement.Business.Services
{
    /// <summary>
    /// Bildirim servisi - Kullanıcılara bildirim gönderme işlemlerini yönetir
    /// </summary>
    public interface INotificationService
    {
        Task<bool> CreateNotificationAsync(string userId, string title, string message, string type = "Info", int? relatedRequestId = null, string? link = null);
        Task<bool> NotifyRequestAssignmentAsync(int requestId, string assignedUserId, string assignedByUserId);
        Task<bool> NotifyRequestStatusChangeAsync(int requestId, string oldStatus, string newStatus, string changedByUserId);
        Task<bool> NotifyNewNoteAsync(int requestId, int noteId, string noteAddedByUserId);
    }

    public class NotificationService : INotificationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(IUnitOfWork unitOfWork, ILogger<NotificationService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        /// <summary>
        /// Genel bildirim oluşturma
        /// </summary>
        public async Task<bool> CreateNotificationAsync(string userId, string title, string message, string type = "Info", int? relatedRequestId = null, string? link = null)
        {
            try
            {
                _logger.LogInformation("🔄 Creating notification: UserId={UserId}, Title={Title}, Type={Type}", userId, title, type);
                
                var notification = new Notification
                {
                    UserId = userId,
                    Title = title,
                    Message = message,
                    NotificationType = type,
                    RelatedRequestId = relatedRequestId,
                    Link = link,
                    IsRead = false,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };

                _logger.LogInformation("🗄️ Adding notification to repository...");
                await _unitOfWork.NotificationRepository.AddAsync(notification);
                
                _logger.LogInformation("💾 Committing to database...");
                var result = await _unitOfWork.CommitAsync();
                _logger.LogInformation("✅ Database commit result: {Result} affected rows", result);

                _logger.LogInformation("📢 Notification created successfully for user {UserId}: {Title}", userId, title);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Failed to create notification for user {UserId}: {Title}", userId, title);
                _logger.LogError(ex, "Exception details: {ExceptionType} - {ExceptionMessage}", ex.GetType().Name, ex.Message);
                if (ex.InnerException != null)
                {
                    _logger.LogError(ex.InnerException, "Inner exception: {InnerExceptionType} - {InnerExceptionMessage}", 
                        ex.InnerException.GetType().Name, ex.InnerException.Message);
                }
                return false;
            }
        }

        /// <summary>
        /// Talep atama bildirimi
        /// </summary>
        public async Task<bool> NotifyRequestAssignmentAsync(int requestId, string assignedUserId, string assignedByUserId)
        {
            try
            {
                var request = await _unitOfWork.RequestRepository.GetByIdAsync(requestId);
                if (request == null) return false;

                var assignedUser = await _unitOfWork.UserRepository.GetByIdAsync(assignedUserId);
                var assignedByUser = await _unitOfWork.UserRepository.GetByIdAsync(assignedByUserId);

                if (assignedUser == null || assignedByUser == null) return false;

                var title = "Yeni Talep Atandı";
                var message = $"#{requestId} - {request.Title} talebi size {assignedByUser.FullName} tarafından atandı.";
                var link = $"/Request/Details/{requestId}";

                return await CreateNotificationAsync(assignedUserId, title, message, "Info", requestId, link);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Failed to create assignment notification for request {RequestId}", requestId);
                return false;
            }
        }

        /// <summary>
        /// Talep durum değişikliği bildirimi
        /// </summary>
        public async Task<bool> NotifyRequestStatusChangeAsync(int requestId, string oldStatus, string newStatus, string changedByUserId)
        {
            try
            {
                var request = await _unitOfWork.RequestRepository.GetByIdAsync(requestId);
                if (request == null) return false;

                var changedByUser = await _unitOfWork.UserRepository.GetByIdAsync(changedByUserId);
                if (changedByUser == null) return false;

                // Talep sahibine bildir
                var title = "Talep Durumu Güncellendi";
                var message = $"#{requestId} - {request.Title} talebinizin durumu '{GetStatusDisplayName(oldStatus)}' → '{GetStatusDisplayName(newStatus)}' olarak güncellendi.";
                var link = $"/Request/Details/{requestId}";

                var result = await CreateNotificationAsync(request.CreatedById, title, message, "Info", requestId, link);

                // Eğer atanmış kişi varsa ona da bildir (talep sahibi değilse)
                if (!string.IsNullOrEmpty(request.AssignedToId) && request.AssignedToId != request.CreatedById)
                {
                    var assignedMessage = $"#{requestId} - {request.Title} talebinin durumu '{GetStatusDisplayName(oldStatus)}' → '{GetStatusDisplayName(newStatus)}' olarak güncellendi.";
                    await CreateNotificationAsync(request.AssignedToId, title, assignedMessage, "Info", requestId, link);
                }

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Failed to create status change notification for request {RequestId}", requestId);
                return false;
            }
        }

        /// <summary>
        /// Yeni not ekleme bildirimi
        /// </summary>
        public async Task<bool> NotifyNewNoteAsync(int requestId, int noteId, string noteAddedByUserId)
        {
            try
            {
                var request = await _unitOfWork.RequestRepository.GetByIdAsync(requestId);
                var note = await _unitOfWork.RequestNoteRepository.GetByIdAsync(noteId);
                var noteAddedByUser = await _unitOfWork.UserRepository.GetByIdAsync(noteAddedByUserId);

                if (request == null || note == null || noteAddedByUser == null) return false;

                var title = "Yeni Not Eklendi";
                var link = $"/Request/Details/{requestId}#note-{noteId}";

                var notifiedUsers = new HashSet<string>();

                // Talep sahibine bildir (kendisi eklemediyse)
                if (request.CreatedById != noteAddedByUserId)
                {
                    var message = $"#{requestId} - {request.Title} talebinize {noteAddedByUser.FullName} tarafından yeni not eklendi.";
                    await CreateNotificationAsync(request.CreatedById, title, message, "Info", requestId, link);
                    notifiedUsers.Add(request.CreatedById);
                }

                // Atanmış kişiye bildir (kendisi eklemediyse ve daha önce bildirilmediyse)
                if (!string.IsNullOrEmpty(request.AssignedToId) && 
                    request.AssignedToId != noteAddedByUserId && 
                    !notifiedUsers.Contains(request.AssignedToId))
                {
                    var message = $"#{requestId} - {request.Title} talebine {noteAddedByUser.FullName} tarafından yeni not eklendi.";
                    await CreateNotificationAsync(request.AssignedToId, title, message, "Info", requestId, link);
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Failed to create note notification for request {RequestId}", requestId);
                return false;
            }
        }

        private string GetStatusDisplayName(string status)
        {
            return status switch
            {
                "Bekliyor" => "Bekliyor",
                "Onaylandi" => "Onaylandı", 
                "IslemeAlindi" => "İşleme Alındı",
                "Bitti" => "Bitti",
                "Iptal" => "İptal",
                _ => status
            };
        }
    }
}
