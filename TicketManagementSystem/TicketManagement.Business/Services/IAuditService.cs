using TicketManagement.Models.Entities;

namespace TicketManagement.Business.Services
{
    /// <summary>
    /// Audit loglama servisi interface'i
    /// Talep işlemleri audit loglama işlevlerini tanımlar
    /// </summary>
    public interface IAuditService
    {
        /// <summary>
        /// Talep işlem geçmişine log ekler
        /// </summary>
        /// <param name="requestId">Talep ID'si</param>
        /// <param name="userId">İşlemi yapan kullanıcı ID'si</param>
        /// <param name="actionType">İşlem türü</param>
        /// <param name="description">İşlem açıklaması</param>
        /// <param name="oldValue">Eski değer (JSON format)</param>
        /// <param name="newValue">Yeni değer (JSON format)</param>
        /// <param name="ipAddress">IP adresi</param>
        /// <param name="userAgent">User agent</param>
        /// <returns>Oluşturulan audit log</returns>
        Task<RequestAuditLog> LogAsync(
            int requestId, 
            string userId, 
            string actionType, 
            string description,
            string? oldValue = null, 
            string? newValue = null, 
            string? ipAddress = null, 
            string? userAgent = null);

        /// <summary>
        /// Talep oluşturulması logunu ekler
        /// </summary>
        /// <param name="request">Oluşturulan talep</param>
        /// <param name="userId">Oluşturan kullanıcı ID'si</param>
        /// <param name="ipAddress">IP adresi</param>
        /// <param name="userAgent">User agent</param>
        /// <returns>Task</returns>
        Task LogRequestCreatedAsync(Request request, string userId, string? ipAddress = null, string? userAgent = null);

        /// <summary>
        /// Talep durumu değişikliği logunu ekler
        /// </summary>
        /// <param name="requestId">Talep ID'si</param>
        /// <param name="userId">İşlemi yapan kullanıcı ID'si</param>
        /// <param name="oldStatus">Eski durum</param>
        /// <param name="newStatus">Yeni durum</param>
        /// <param name="ipAddress">IP adresi</param>
        /// <param name="userAgent">User agent</param>
        /// <returns>Task</returns>
        Task LogStatusChangeAsync(int requestId, string userId, string oldStatus, string newStatus, string? ipAddress = null, string? userAgent = null);

        /// <summary>
        /// Talep atama değişikliği logunu ekler
        /// </summary>
        /// <param name="requestId">Talep ID'si</param>
        /// <param name="userId">İşlemi yapan kullanıcı ID'si</param>
        /// <param name="oldAssigneeId">Eski atanan kişi ID'si</param>
        /// <param name="newAssigneeId">Yeni atanan kişi ID'si</param>
        /// <param name="ipAddress">IP adresi</param>
        /// <param name="userAgent">User agent</param>
        /// <returns>Task</returns>
        Task LogAssignmentChangeAsync(int requestId, string userId, string? oldAssigneeId, string? newAssigneeId, string? ipAddress = null, string? userAgent = null);

        /// <summary>
        /// Talep iptal logunu ekler
        /// </summary>
        /// <param name="requestId">Talep ID'si</param>
        /// <param name="userId">İşlemi yapan kullanıcı ID'si</param>
        /// <param name="cancelReason">İptal nedeni</param>
        /// <param name="ipAddress">IP adresi</param>
        /// <param name="userAgent">User agent</param>
        /// <returns>Task</returns>
        Task LogRequestCancelAsync(int requestId, string userId, string cancelReason, string? ipAddress = null, string? userAgent = null);

        /// <summary>
        /// Talep güncelleme logunu ekler
        /// </summary>
        /// <param name="requestId">Talep ID'si</param>
        /// <param name="userId">İşlemi yapan kullanıcı ID'si</param>
        /// <param name="changes">Değişiklik detayları</param>
        /// <param name="ipAddress">IP adresi</param>
        /// <param name="userAgent">User agent</param>
        /// <returns>Task</returns>
        Task LogRequestUpdateAsync(int requestId, string userId, string changes, string? ipAddress = null, string? userAgent = null);

        /// <summary>
        /// Belirtilen talep için audit loglarını getirir
        /// </summary>
        /// <param name="requestId">Talep ID'si</param>
        /// <returns>Audit logları listesi</returns>
        Task<IEnumerable<RequestAuditLog>> GetRequestAuditLogsAsync(int requestId);

        /// <summary>
        /// Belirtilen kullanıcı için audit loglarını getirir
        /// </summary>
        /// <param name="userId">Kullanıcı ID'si</param>
        /// <param name="pageNumber">Sayfa numarası</param>
        /// <param name="pageSize">Sayfa boyutu</param>
        /// <returns>Audit logları listesi</returns>
        Task<IEnumerable<RequestAuditLog>> GetUserAuditLogsAsync(string userId, int pageNumber = 1, int pageSize = 50);
    }
}
