using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TicketManagement.Models.Entities
{
    /// <summary>
    /// Talep işlem geçmişi entity'si
    /// Talep üzerinde yapılan tüm işlemlerin kaydını tutar
    /// </summary>
    public class RequestAuditLog
    {
        /// <summary>
        /// Log benzersiz ID'si (Primary Key)
        /// </summary>
        [Key]
        public int LogId { get; set; }

        /// <summary>
        /// Id property alias (Controller compatibility için)
        /// </summary>
        [NotMapped]
        public int Id => LogId;

        /// <summary>
        /// İlgili talep ID'si
        /// </summary>
        [Required]
        public int RequestId { get; set; }

        /// <summary>
        /// İşlemi yapan kullanıcı ID'si
        /// </summary>
        [Required]
        [StringLength(450)]
        public string UserId { get; set; } = string.Empty;

        /// <summary>
        /// İşlem türü (Created, StatusChanged, Updated, Assigned, etc.)
        /// </summary>
        [Required]
        [StringLength(100)]
        public string ActionType { get; set; } = string.Empty;

        /// <summary>
        /// İşlem açıklaması
        /// </summary>
        [Required]
        [StringLength(500)]
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Eski değer (JSON format)
        /// </summary>
        [StringLength(2000)]
        public string? OldValue { get; set; }

        /// <summary>
        /// Yeni değer (JSON format)
        /// </summary>
        [StringLength(2000)]
        public string? NewValue { get; set; }

        /// <summary>
        /// İşlem tarihi
        /// </summary>
        public DateTime ActionDate { get; set; } = DateTime.Now;

        /// <summary>
        /// Kullanıcının IP adresi
        /// </summary>
        [StringLength(45)]
        public string? IpAddress { get; set; }

        /// <summary>
        /// Kullanıcının user agent bilgisi
        /// </summary>
        [StringLength(500)]
        public string? UserAgent { get; set; }

        // Navigation Properties
        /// <summary>
        /// İlgili talep
        /// </summary>
        [ForeignKey(nameof(RequestId))]
        public virtual Request Request { get; set; } = null!;

        /// <summary>
        /// İşlemi yapan kullanıcı
        /// </summary>
        [ForeignKey(nameof(UserId))]
        public virtual User User { get; set; } = null!;
    }

    /// <summary>
    /// Audit log işlem türleri enum'u
    /// </summary>
    public static class AuditActionTypes
    {
        public const string RequestCreated = "REQUEST_CREATED";
        public const string RequestUpdated = "REQUEST_UPDATED";
        public const string StatusChanged = "STATUS_CHANGED";
        public const string RequestAssigned = "REQUEST_ASSIGNED";
        public const string RequestCanceled = "REQUEST_CANCELED";
        public const string NoteAdded = "NOTE_ADDED";
        public const string NoteDeleted = "NOTE_DELETED";
        public const string PriorityChanged = "PRIORITY_CHANGED";
        public const string DueDateChanged = "DUE_DATE_CHANGED";
        public const string RequestDeleted = "REQUEST_DELETED";
        public const string RequestRestored = "REQUEST_RESTORED";
    }
}
