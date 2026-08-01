using System.ComponentModel.DataAnnotations;

namespace TicketManagement.Models.DTOs
{
    /// <summary>
    /// Talep DTO - API'lar arası veri transferi için
    /// </summary>
    public class RequestDto
    {
        public int RequestId { get; set; }
        
        [Required(ErrorMessage = "Başlık gereklidir")]
        [StringLength(200, ErrorMessage = "Başlık maksimum 200 karakter olabilir")]
        public string Title { get; set; } = string.Empty;
        
        [Required(ErrorMessage = "Mesaj gereklidir")]
        [StringLength(2000, ErrorMessage = "Mesaj maksimum 2000 karakter olabilir")]
        public string Message { get; set; } = string.Empty;
        
        public string CreatedById { get; set; } = string.Empty;
        public string CreatedByName { get; set; } = string.Empty;
        
        public string? AssignedToId { get; set; }
        public string? AssignedToName { get; set; }
        
        public string Status { get; set; } = "Bekliyor";
        public string StatusDisplayName => GetStatusDisplayName();
        
        public int Priority { get; set; } = 2;
        public string PriorityDisplayName => GetPriorityDisplayName();
        public string PriorityColorClass => GetPriorityColorClass();
        
        public DateTime CreateDate { get; set; }
        public DateTime? ApproveDate { get; set; }
        public DateTime? ProcessingDate { get; set; }
        public DateTime? CompletionDate { get; set; }
        public DateTime? ExpirationDate { get; set; }
        public int? EstimatedDuration { get; set; }
        
        public DateTime? CancelDate { get; set; }
        public string? CancelReason { get; set; }
        
        public int NotesCount { get; set; }
        public bool IsOverdue => ExpirationDate.HasValue && ExpirationDate < DateTime.Now && Status != "Bitti" && Status != "İptal";
        public bool IsExpiringSoon => ExpirationDate.HasValue && ExpirationDate <= DateTime.Now.AddHours(24) && Status != "Bitti" && Status != "İptal";

        private string GetStatusDisplayName()
        {
            return Status switch
            {
                "Bekliyor" => "Bekliyor",
                "Onaylandi" => "Onaylandı", 
                "IslemeAlindi" => "İşleme Alındı",
                "Bitti" => "Bitti",
                "Iptal" => "İptal",
                "ZamanAsimi" => "Zaman Aşımı",
                "Reddedildi" => "Reddedildi",
                _ => "Bilinmeyen"
            };
        }

        private string GetPriorityDisplayName()
        {
            return Priority switch
            {
                1 => "Düşük",
                2 => "Orta", 
                3 => "Yüksek",
                4 => "Kritik",
                _ => "Orta"
            };
        }

        private string GetPriorityColorClass()
        {
            return Priority switch
            {
                1 => "text-success",
                2 => "text-primary",
                3 => "text-warning", 
                4 => "text-danger",
                _ => "text-primary"
            };
        }
    }

    /// <summary>
    /// Talep oluşturma DTO
    /// </summary>
    public class CreateRequestDto
    {
        [Required(ErrorMessage = "Başlık gereklidir")]
        [StringLength(200, ErrorMessage = "Başlık maksimum 200 karakter olabilir")]
        public string Title { get; set; } = string.Empty;
        
        [Required(ErrorMessage = "Mesaj gereklidir")]
        [StringLength(2000, ErrorMessage = "Mesaj maksimum 2000 karakter olabilir")]
        public string Message { get; set; } = string.Empty;
        
        public string? AssignedToId { get; set; }
        
        [Range(1, 4, ErrorMessage = "Öncelik 1-4 arasında olmalıdır")]
        public int Priority { get; set; } = 2;
        
        [Range(1, 720, ErrorMessage = "Tahmini süre 1-720 saat arasında olmalıdır")]
        public int? EstimatedDuration { get; set; }
        
        public DateTime? ExpirationDate { get; set; }
    }

    /// <summary>
    /// Talep güncelleme DTO
    /// </summary>
    public class UpdateRequestDto
    {
        [Required(ErrorMessage = "Talep ID gereklidir")]
        public int RequestId { get; set; }
        
        [StringLength(200, ErrorMessage = "Başlık maksimum 200 karakter olabilir")]
        public string? Title { get; set; }
        
        [StringLength(2000, ErrorMessage = "Mesaj maksimum 2000 karakter olabilir")]
        public string? Message { get; set; }
        
        public string? AssignedToId { get; set; }
        
        [Range(1, 4, ErrorMessage = "Öncelik 1-4 arasında olmalıdır")]
        public int? Priority { get; set; }
        
        [Range(1, 720, ErrorMessage = "Tahmini süre 1-720 saat arasında olmalıdır")]
        public int? EstimatedDuration { get; set; }
        
        public DateTime? ExpirationDate { get; set; }
    }

    /// <summary>
    /// Talep durumu güncelleme DTO
    /// </summary>
    public class UpdateRequestStatusDto
    {
        [Required(ErrorMessage = "Talep ID gereklidir")]
        public int RequestId { get; set; }
        
        [Required(ErrorMessage = "Durum gereklidir")]
        public string Status { get; set; } = string.Empty;
        
        [StringLength(500, ErrorMessage = "Not maksimum 500 karakter olabilir")]
        public string? Note { get; set; }
        
        [StringLength(500, ErrorMessage = "İptal nedeni maksimum 500 karakter olabilir")]
        public string? CancelReason { get; set; }
    }

    /// <summary>
    /// Dashboard için talep özet DTO
    /// </summary>
    public class RequestSummaryDto
    {
        public int TotalRequests { get; set; }
        public int PendingRequests { get; set; }
        public int ApprovedRequests { get; set; }
        public int InProgressRequests { get; set; }
        public int CompletedRequests { get; set; }
        public int CancelledRequests { get; set; }
        public int OverdueRequests { get; set; }
        public int ExpiringSoonRequests { get; set; }
    }
}
