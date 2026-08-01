using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TicketManagement.Models.Entities
{
    /// <summary>
    /// Bildirim entity'si
    /// Kullanıcılara gönderilen bildirimları yönetir
    /// </summary>
    public class Notification
    {
        /// <summary>
        /// Bildirim benzersiz ID'si (Primary Key)
        /// </summary>
        [Key]
        public int NotificationId { get; set; }

        /// <summary>
        /// Bildirimin gönderileceği kullanıcı ID'si (Foreign Key)
        /// </summary>
        [Required]
        public string UserId { get; set; } = string.Empty;

        /// <summary>
        /// Bildirim başlığı
        /// </summary>
        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Bildirim mesajı
        /// </summary>
        [Required]
        [StringLength(500)]
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Bildirim türü (Info, Warning, Success, Error)
        /// </summary>
        [StringLength(50)]
        public string NotificationType { get; set; } = "Info";

        /// <summary>
        /// Bildirimin okunup okunmadığı
        /// </summary>
        public bool IsRead { get; set; } = false;

        /// <summary>
        /// Bildirim oluşturma tarihi
        /// </summary>
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        /// <summary>
        /// Bildirim okuma tarihi
        /// </summary>
        public DateTime? ReadAt { get; set; }

        /// <summary>
        /// Bildirimin yönlendireceği link (örn: ilgili talep sayfası)
        /// </summary>
        [StringLength(500)]
        public string? Link { get; set; }

        /// <summary>
        /// İlişkili talep ID'si (eğer talep ile ilgili bildirimse)
        /// </summary>
        public int? RelatedRequestId { get; set; }

        /// <summary>
        /// Bildirimin aktif olup olmadığı
        /// </summary>
        public bool IsActive { get; set; } = true;

        // Navigation Properties - İlişkili varlıklar
        /// <summary>
        /// Bildirimin gönderildiği kullanıcı
        /// </summary>
        [ForeignKey("UserId")]
        public virtual User User { get; set; } = null!;

        /// <summary>
        /// İlişkili talep (eğer varsa)
        /// </summary>
        [ForeignKey("RelatedRequestId")]
        public virtual Request? RelatedRequest { get; set; }
    }
}
