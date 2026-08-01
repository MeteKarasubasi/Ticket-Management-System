using System.ComponentModel.DataAnnotations;

namespace TicketManagement.Models.DTOs
{
    /// <summary>
    /// Kullanıcı DTO - API'lar arası veri transferi için
    /// Şifre gibi hassas bilgileri içermez
    /// </summary>
    public class UserDto
    {
        public string Id { get; set; } = string.Empty;
        
        [Required(ErrorMessage = "Kullanıcı adı gereklidir")]
        [StringLength(100, ErrorMessage = "Kullanıcı adı maksimum 100 karakter olabilir")]
        public string UserName { get; set; } = string.Empty;
        
        [Required(ErrorMessage = "Tam ad gereklidir")]
        [StringLength(100, ErrorMessage = "Tam ad maksimum 100 karakter olabilir")]
        public string FullName { get; set; } = string.Empty;
        
        [Required(ErrorMessage = "E-posta gereklidir")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz")]
        public string Email { get; set; } = string.Empty;
        
        [Required(ErrorMessage = "Rol seçimi gereklidir")]
        public string UserRole { get; set; } = "Standard";
        
        public bool IsActive { get; set; } = true;
        
        public DateTime CreatedAt { get; set; }
        
        public DateTime? LastLoginDate { get; set; }
        
        public int CreatedRequestsCount { get; set; }
        
        public int AssignedRequestsCount { get; set; }
    }

    /// <summary>
    /// Kullanıcı oluşturma DTO
    /// </summary>
    public class CreateUserDto
    {
        [Required(ErrorMessage = "Kullanıcı adı gereklidir")]
        [StringLength(100, ErrorMessage = "Kullanıcı adı maksimum 100 karakter olabilir")]
        public string UserName { get; set; } = string.Empty;
        
        [Required(ErrorMessage = "Tam ad gereklidir")]
        [StringLength(100, ErrorMessage = "Tam ad maksimum 100 karakter olabilir")]
        public string FullName { get; set; } = string.Empty;
        
        [Required(ErrorMessage = "E-posta gereklidir")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz")]
        public string Email { get; set; } = string.Empty;
        
        [Required(ErrorMessage = "Şifre gereklidir")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6, en fazla 100 karakter olmalıdır")]
        public string Password { get; set; } = string.Empty;
        
        [Required(ErrorMessage = "Rol seçimi gereklidir")]
        public string UserRole { get; set; } = "Standard";
        
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// Kullanıcı güncelleme DTO
    /// </summary>
    public class UpdateUserDto
    {
        [Required(ErrorMessage = "Kullanıcı ID gereklidir")]
        public string Id { get; set; } = string.Empty;
        
        [StringLength(100, ErrorMessage = "Tam ad maksimum 100 karakter olabilir")]
        public string? FullName { get; set; }
        
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz")]
        public string? Email { get; set; }
        
        public string? UserRole { get; set; }
        
        public bool? IsActive { get; set; }
    }

    /// <summary>
    /// Kullanıcı arama için basit DTO
    /// Dinamik arama özelliği için kullanılır
    /// </summary>
    public class UserSearchDto
    {
        public string Id { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }
}
