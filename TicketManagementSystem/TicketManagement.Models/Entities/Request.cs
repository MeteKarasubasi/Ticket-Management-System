using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TicketManagement.Models.Entities
{
    /// <summary>
    /// İş Emri/Talep entity'si
    /// Sistemdeki tüm talep işlemlerini yönetir
    /// </summary>
    public class Request
    {
        /// <summary>
        /// Talep benzersiz ID'si (Primary Key)
        /// </summary>
        [Key]
        public int RequestId { get; set; }

        /// <summary>
        /// Id property alias (Controller compatibility için)
        /// </summary>
        [NotMapped]
        public int Id => RequestId;

        /// <summary>
        /// Talep başlığı/konusu
        /// </summary>
        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Talep detay mesajı
        /// </summary>
        [Required]
        [StringLength(2000)]
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// Talebi oluşturan kullanıcı ID'si (Foreign Key)
        /// </summary>
        [Required]
        public string CreatedById { get; set; } = string.Empty;

        /// <summary>
        /// Talebin atandığı kullanıcı ID'si (Foreign Key - Nullable)
        /// </summary>
        public string? AssignedToId { get; set; }

        /// <summary>
        /// Talep durumu (Bekliyor, Onaylandı, İşleme Alındı, Bitti, İptal)
        /// </summary>
        [Required]
        [StringLength(50)]
        public string Status { get; set; } = "Bekliyor";

        /// <summary>
        /// Talep oluşturma tarihi
        /// </summary>
        public DateTime CreateDate { get; set; } = DateTime.Now;

        /// <summary>
        /// Onay tarihi
        /// </summary>
        public DateTime? ApproveDate { get; set; }

        /// <summary>
        /// Onay tarihi alias (View compatibility için)
        /// </summary>
        [NotMapped]
        public DateTime? ApprovalDate 
        { 
            get => ApproveDate; 
            set => ApproveDate = value; 
        }

        /// <summary>
        /// İşleme alınma tarihi
        /// </summary>
        public DateTime? ProcessingDate { get; set; }

        /// <summary>
        /// Tamamlanma tarihi
        /// </summary>
        public DateTime? CompletionDate { get; set; }

        /// <summary>
        /// Zaman aşımı tarihi
        /// </summary>
        public DateTime? ExpirationDate { get; set; }

        /// <summary>
        /// Tahmini süre (saat cinsinden)
        /// </summary>
        public int? EstimatedDuration { get; set; }

        /// <summary>
        /// İptal tarihi
        /// </summary>
        public DateTime? CancelDate { get; set; }

        /// <summary>
        /// İptal nedeni
        /// </summary>
        [StringLength(500)]
        public string? CancelReason { get; set; }

        /// <summary>
        /// Öncelik seviyesi (1: Düşük, 2: Orta, 3: Yüksek, 4: Kritik)
        /// </summary>
        public int Priority { get; set; } = 2; // 2 = Normal

        /// <summary>
        /// Öncelik seviyesinin string karşılığı
        /// </summary>
        [NotMapped]
        public string PriorityName 
        { 
            get => Priority switch
            {
                1 => "Düşük",
                2 => "Normal", 
                3 => "Yüksek",
                4 => "Kritik",
                _ => "Normal"
            };
        }

        // Navigation Properties - İlişkili varlıklar
        /// <summary>
        /// Talebi oluşturan kullanıcı
        /// </summary>
        [ForeignKey("CreatedById")]
        public virtual User CreatedBy { get; set; } = null!;

        /// <summary>
        /// Talebin atandığı kullanıcı
        /// </summary>
        [ForeignKey("AssignedToId")]
        public virtual User? AssignedTo { get; set; }

        /// <summary>
        /// Talep ile ilgili notlar
        /// </summary>
        public virtual ICollection<RequestNote> RequestNotes { get; set; } = new List<RequestNote>();
    }
}
