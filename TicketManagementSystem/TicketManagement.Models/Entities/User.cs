using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace TicketManagement.Models.Entities
{
    /// <summary>
    /// Kullanıcı entity'si - ASP.NET Identity'den inherit eder
    /// Bu sınıf kullanıcıların temel bilgilerini ve rol durumlarını tutar
    /// </summary>
    public class User : IdentityUser
    {
        /// <summary>
        /// Kullanıcının tam adı
        /// </summary>
        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        /// <summary>
        /// Kullanıcının oluşturulma tarihi
        /// </summary>
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        /// <summary>
        /// Kullanıcının aktif/pasif durumu
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Kullanıcının rol türü (Admin, Yetkili, Standard)
        /// </summary>
        [Required]
        [StringLength(50)]
        public string UserRole { get; set; } = "Standard";

        /// <summary>
        /// Son giriş tarihi
        /// </summary>
        public DateTime? LastLoginDate { get; set; }

        // Navigation Properties - İlişkili tablolarla bağlantı
        /// <summary>
        /// Kullanıcının oluşturduğu talepler
        /// </summary>
        public virtual ICollection<Request> CreatedRequests { get; set; } = new List<Request>();

        /// <summary>
        /// Kullanıcıya atanmış talepler
        /// </summary>
        public virtual ICollection<Request> AssignedRequests { get; set; } = new List<Request>();

        /// <summary>
        /// Kullanıcının eklediği notlar
        /// </summary>
        public virtual ICollection<RequestNote> RequestNotes { get; set; } = new List<RequestNote>();

        /// <summary>
        /// Kullanıcıya gelen bildirimler
        /// </summary>
        public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    }
}
