using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TicketManagement.Models.Entities
{
    /// <summary>
    /// Talep Notu entity'si
    /// İş emirlerine eklenen notları yönetir
    /// </summary>
    public class RequestNote
    {
        /// <summary>
        /// Not benzersiz ID'si (Primary Key)
        /// </summary>
        [Key]
        public int NoteId { get; set; }

        /// <summary>
        /// İlişkili talep ID'si (Foreign Key)
        /// </summary>
        [Required]
        public int RequestId { get; set; }

        /// <summary>
        /// Notu ekleyen kullanıcı ID'si (Foreign Key)
        /// </summary>
        [Required]
        public string AddedById { get; set; } = string.Empty;

        /// <summary>
        /// Not içeriği
        /// </summary>
        [Required]
        [StringLength(1000)]
        public string NoteText { get; set; } = string.Empty;

        /// <summary>
        /// Notun oluşturulma tarihi
        /// </summary>
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        /// <summary>
        /// Notun türü (Bilgi, Uyarı, Önemli vs.)
        /// </summary>
        [StringLength(50)]
        public string NoteType { get; set; } = "Bilgi";

        /// <summary>
        /// Özel not mu? (Sadece ekleyen ve atanan kişi görebilir)
        /// </summary>
        public bool IsPrivate { get; set; } = false;

        /// <summary>
        /// Not aktif mi? (Soft delete için)
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// Not güncellenme tarihi
        /// </summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// Not silinme tarihi
        /// </summary>
        public DateTime? DeletedAt { get; set; }

        /// <summary>
        /// Notu silen kullanıcı ID'si
        /// </summary>
        [StringLength(450)]
        public string? DeletedById { get; set; }

        /// <summary>
        /// Notun görünürlüğü (Backward compatibility için)
        /// </summary>
        [NotMapped]
        public bool IsPublic 
        { 
            get => IsActive && !IsPrivate; 
            set { /* Backward compatibility */ } 
        }

        // Navigation Properties - İlişkili varlıklar
        /// <summary>
        /// Notun ait olduğu talep
        /// </summary>
        [ForeignKey("RequestId")]
        public virtual Request Request { get; set; } = null!;

        /// <summary>
        /// Notu ekleyen kullanıcı
        /// </summary>
        [ForeignKey("AddedById")]
        public virtual User AddedBy { get; set; } = null!;
    }
}
