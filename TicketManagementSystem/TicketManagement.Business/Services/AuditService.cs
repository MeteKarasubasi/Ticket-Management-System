using Microsoft.Extensions.Logging;
using TicketManagement.Data.UnitOfWork;
using TicketManagement.Models.Entities;

namespace TicketManagement.Business.Services
{
    /// <summary>
    /// Audit loglama servisi implementation'ı
    /// Talep işlemleri audit loglama işlevlerini gerçekleştirir
    /// </summary>
    public class AuditService : IAuditService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<AuditService> _logger;

        public AuditService(IUnitOfWork unitOfWork, ILogger<AuditService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        /// <summary>
        /// Genel audit log ekleme metodu
        /// </summary>
        public async Task<RequestAuditLog> LogAsync(
            int requestId, 
            string userId, 
            string actionType, 
            string description, 
            string? oldValue = null, 
            string? newValue = null, 
            string? ipAddress = null, 
            string? userAgent = null)
        {
            try
            {
                var auditLog = new RequestAuditLog
                {
                    RequestId = requestId,
                    UserId = userId,
                    ActionType = actionType,
                    Description = description,
                    OldValue = oldValue,
                    NewValue = newValue,
                    IpAddress = ipAddress,
                    UserAgent = userAgent,
                    ActionDate = DateTime.Now
                };

                var savedLog = _unitOfWork.RequestAuditLogRepository.Add(auditLog);
                await _unitOfWork.CommitAsync();

                _logger.LogInformation("Audit log created: RequestId={RequestId}, Action={ActionType}, User={UserId}", 
                    requestId, actionType, userId);

                return savedLog;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create audit log for RequestId={RequestId}, Action={ActionType}", 
                    requestId, actionType);
                throw;
            }
        }

        /// <summary>
        /// Talep oluşturulması logunu ekler
        /// </summary>
        public async Task LogRequestCreatedAsync(Request request, string userId, string? ipAddress = null, string? userAgent = null)
        {
            var truncatedMessage = request.Message?.Length > 100 
                ? request.Message.Substring(0, 100) + "..." 
                : request.Message;
                
            var newValue = $"Talep başlığı: {request.Title}, " +
                          $"Mesaj: {truncatedMessage}, " +
                          $"Öncelik: {request.Priority}, " +
                          $"Tahmini süre: {request.EstimatedDuration} gün";

            await LogAsync(
                request.Id,
                userId,
                AuditActionTypes.RequestCreated,
                $"Yeni talep oluşturuldu: '{request.Title}'",
                null,
                newValue,
                ipAddress,
                userAgent
            );
        }

        /// <summary>
        /// Talep durumu değişikliği logunu ekler
        /// </summary>
        public async Task LogStatusChangeAsync(int requestId, string userId, string oldStatus, string newStatus, string? ipAddress = null, string? userAgent = null)
        {
            var statusDisplayNames = new Dictionary<string, string>
            {
                { "Bekliyor", "Bekliyor" },
                { "Onaylandi", "Onaylandı" },
                { "IslemeAlindi", "İşleme Alındı" },
                { "Bitti", "Tamamlandı" },
                { "Iptal", "İptal Edildi" }
            };

            var oldDisplayName = statusDisplayNames.GetValueOrDefault(oldStatus, oldStatus);
            var newDisplayName = statusDisplayNames.GetValueOrDefault(newStatus, newStatus);
            
            var oldValue = $"Durum: {oldDisplayName}";
            var newValue = $"Durum: {newDisplayName}";

            await LogAsync(
                requestId,
                userId,
                AuditActionTypes.StatusChanged,
                $"Talep durumu değiştirildi: '{oldDisplayName}' → '{newDisplayName}'",
                oldValue,
                newValue,
                ipAddress,
                userAgent
            );
        }

        /// <summary>
        /// Talep atama değişikliği logunu ekler
        /// </summary>
        public async Task LogAssignmentChangeAsync(int requestId, string userId, string? oldAssigneeId, string? newAssigneeId, string? ipAddress = null, string? userAgent = null)
        {
            var oldValue = oldAssigneeId != null ? $"Atanan kullanıcı: {oldAssigneeId}" : "Atama yok";
            var newValue = newAssigneeId != null ? $"Atanan kullanıcı: {newAssigneeId}" : "Atama yok";

            string description;
            if (oldAssigneeId == null && newAssigneeId != null)
            {
                description = "Talep bir kullanıcıya atandı";
            }
            else if (oldAssigneeId != null && newAssigneeId == null)
            {
                description = "Talep ataması kaldırıldı";
            }
            else
            {
                description = "Talep farklı bir kullanıcıya atandı";
            }

            await LogAsync(
                requestId,
                userId,
                AuditActionTypes.RequestAssigned,
                description,
                oldValue,
                newValue,
                ipAddress,
                userAgent
            );
        }

        /// <summary>
        /// Talep iptal logunu ekler
        /// </summary>
        public async Task LogRequestCancelAsync(int requestId, string userId, string cancelReason, string? ipAddress = null, string? userAgent = null)
        {
            var newValue = $"Durum: İptal Edildi, Neden: {cancelReason}";

            await LogAsync(
                requestId,
                userId,
                AuditActionTypes.RequestCanceled,
                $"Talep iptal edildi. Neden: {cancelReason}",
                null,
                newValue,
                ipAddress,
                userAgent
            );
        }

        /// <summary>
        /// Talep güncelleme logunu ekler
        /// </summary>
        public async Task LogRequestUpdateAsync(int requestId, string userId, string changes, string? ipAddress = null, string? userAgent = null)
        {
            await LogAsync(
                requestId,
                userId,
                AuditActionTypes.RequestUpdated,
                $"Talep güncellendi: {changes}",
                null,
                changes,
                ipAddress,
                userAgent
            );
        }

        /// <summary>
        /// Belirtilen talep için audit loglarını getirir
        /// </summary>
        public async Task<IEnumerable<RequestAuditLog>> GetRequestAuditLogsAsync(int requestId)
        {
            try
            {
                var logs = _unitOfWork.RequestAuditLogRepository
                    .GetWhere(log => log.RequestId == requestId)
                    .OrderByDescending(log => log.ActionDate)
                    .ToList();

                return logs;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get audit logs for RequestId={RequestId}", requestId);
                return Enumerable.Empty<RequestAuditLog>();
            }
        }

        /// <summary>
        /// Belirtilen kullanıcı için audit loglarını getirir
        /// </summary>
        public async Task<IEnumerable<RequestAuditLog>> GetUserAuditLogsAsync(string userId, int pageNumber = 1, int pageSize = 50)
        {
            try
            {
                var logs = _unitOfWork.RequestAuditLogRepository
                    .GetWhere(log => log.UserId == userId)
                    .OrderByDescending(log => log.ActionDate)
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                return logs;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get audit logs for UserId={UserId}", userId);
                return Enumerable.Empty<RequestAuditLog>();
            }
        }
    }
}
