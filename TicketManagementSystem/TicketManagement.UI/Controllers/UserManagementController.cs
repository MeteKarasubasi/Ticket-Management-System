using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using TicketManagement.Models.Entities;
using TicketManagement.Data.Context;

namespace TicketManagement.UI.Controllers
{
    /// <summary>
    /// Kullanıcı yönetimi controller'ı
    /// Admin kullanıcıların kullanıcı ekleme, silme, güncelleme işlemlerini yapar
    /// </summary>
    [Authorize(Roles = "Admin")]
    public class UserManagementController : Controller
    {
        private readonly UserManager<User> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ILogger<UserManagementController> _logger;
        private readonly ApplicationDbContext _context;

        public UserManagementController(
            UserManager<User> userManager,
            RoleManager<IdentityRole> roleManager,
            ILogger<UserManagementController> logger,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _logger = logger;
            _context = context;
        }

        /// <summary>
        /// Kullanıcı listesi sayfası
        /// </summary>
        public async Task<IActionResult> Index()
        {
            try
            {
                _logger.LogInformation("Kullanıcı listesi yükleniyor...");
                
                // Cache problemini çözmek için direkt veritabanından çek ve async kullan
                var users = await _userManager.Users
                    .OrderByDescending(u => u.CreatedAt)
                    .ToListAsync();
                
                _logger.LogInformation("Toplam {UserCount} kullanıcı bulundu", users.Count);
                
                var userViewModels = new List<UserViewModel>();

                foreach (var user in users)
                {
                    var roles = await _userManager.GetRolesAsync(user);
                    userViewModels.Add(new UserViewModel
                    {
                        User = user,
                        Roles = roles.ToList()
                    });
                    
                    _logger.LogDebug("Kullanıcı eklendi: {UserName} (ID: {UserId})", user.UserName, user.Id);
                }

                _logger.LogInformation("Kullanıcı listesi başarıyla hazırlandı. Toplam: {Count}", userViewModels.Count);
                return View(userViewModels);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading users");
                TempData["ErrorMessage"] = "Kullanıcılar yüklenirken hata oluştu.";
                return View(new List<UserViewModel>());
            }
        }

        /// <summary>
        /// Yeni kullanıcı ekleme sayfası
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new CreateUserViewModel();
            await PopulateRolesAsync(model);
            return View(model);
        }

        /// <summary>
        /// Yeni kullanıcı ekleme işlemi
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateUserViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await PopulateRolesAsync(model);
                return View(model);
            }

            try
            {
                var user = new User
                {
                    UserName = model.UserName,
                    Email = model.Email,
                    FullName = model.FullName,
                    PhoneNumber = model.PhoneNumber,
                    UserRole = model.SelectedRole,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };

                var result = await _userManager.CreateAsync(user, model.Password);

                if (result.Succeeded)
                {
                    _logger.LogInformation("Kullanıcı başarıyla oluşturuldu: {UserName} (ID: {UserId})", user.UserName, user.Id);
                    
                    // Rol ataması
                    if (!string.IsNullOrEmpty(model.SelectedRole))
                    {
                        var roleResult = await _userManager.AddToRoleAsync(user, model.SelectedRole);
                        if (roleResult.Succeeded)
                        {
                            _logger.LogInformation("Kullanıcıya {Role} rolü atandı: {UserName}", model.SelectedRole, user.UserName);
                        }
                        else
                        {
                            _logger.LogWarning("Rol atanamadı: {Errors}", string.Join(", ", roleResult.Errors.Select(e => e.Description)));
                        }
                    }

                    // Veritabanına kayıt edildiğini doğrula
                    var savedUser = await _userManager.FindByIdAsync(user.Id);
                    if (savedUser != null)
                    {
                        _logger.LogInformation("Kullanıcı veritabanında doğrulandı: {UserName}", savedUser.UserName);
                        TempData["SuccessMessage"] = $"Kullanıcı başarıyla oluşturuldu: {user.UserName}";
                    }
                    else
                    {
                        _logger.LogError("Kullanıcı oluşturuldu ancak veritabanında bulunamadı: {UserName}", user.UserName);
                        TempData["ErrorMessage"] = "Kullanıcı oluşturuldu ancak doğrulanamadı.";
                    }
                    
                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating user");
                ModelState.AddModelError(string.Empty, "Kullanıcı oluşturulurken hata oluştu.");
            }

            await PopulateRolesAsync(model);
            return View(model);
        }

        /// <summary>
        /// Kullanıcı düzenleme sayfası
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            var roles = await _userManager.GetRolesAsync(user);

            var model = new EditUserViewModel
            {
                Id = user.Id,
                UserName = user.UserName ?? "",
                Email = user.Email ?? "",
                FullName = user.FullName,
                PhoneNumber = user.PhoneNumber ?? "",
                IsActive = user.IsActive,
                SelectedRole = user.UserRole
            };

            await PopulateRolesAsync(model);
            return View(model);
        }

        /// <summary>
        /// Kullanıcı düzenleme işlemi
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditUserViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await PopulateRolesAsync(model);
                return View(model);
            }

            try
            {
                var user = await _userManager.FindByIdAsync(model.Id);
                if (user == null)
                {
                    return NotFound();
                }

                // Kullanıcı bilgilerini güncelle
                user.UserName = model.UserName;
                user.Email = model.Email;
                user.FullName = model.FullName;
                user.PhoneNumber = model.PhoneNumber;
                user.IsActive = model.IsActive;
                user.UserRole = model.SelectedRole;

                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    // Mevcut rolleri temizle ve yeni rol ata
                    var currentRoles = await _userManager.GetRolesAsync(user);
                    await _userManager.RemoveFromRolesAsync(user, currentRoles);
                    
                    if (!string.IsNullOrEmpty(model.SelectedRole))
                    {
                        await _userManager.AddToRoleAsync(user, model.SelectedRole);
                    }

                    // Şifre değiştir
                    if (!string.IsNullOrEmpty(model.NewPassword))
                    {
                        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                        await _userManager.ResetPasswordAsync(user, token, model.NewPassword);
                    }

                    TempData["SuccessMessage"] = "Kullanıcı başarıyla güncellendi.";
                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating user {UserId}", model.Id);
                ModelState.AddModelError(string.Empty, "Kullanıcı güncellenirken hata oluştu.");
            }

            await PopulateRolesAsync(model);
            return View(model);
        }

        /// <summary>
        /// Kullanıcı silme işlemi
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Json(new { success = false, message = "Geçersiz kullanıcı ID'si" });
            }

            try
            {
                var user = await _userManager.FindByIdAsync(id);
                if (user == null)
                {
                    return Json(new { success = false, message = "Kullanıcı bulunamadı" });
                }

                // Kendi kendini silmeye izin verme
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser?.Id == id)
                {
                    return Json(new { success = false, message = "Kendi hesabınızı silemezsiniz" });
                }

                // Soft delete (IsActive = false)
                user.IsActive = false;
                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    _logger.LogInformation("User {UserId} deactivated by {AdminId}", id, currentUser?.Id);
                    return Json(new { success = true, message = "Kullanıcı başarıyla pasif duruma alındı" });
                }

                return Json(new { success = false, message = "Kullanıcı silinirken hata oluştu" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting user {UserId}", id);
                return Json(new { success = false, message = "Beklenmeyen bir hata oluştu" });
            }
        }

        /// <summary>
        /// Kullanıcı aktivasyon durumu değiştirme
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Json(new { success = false, message = "Geçersiz kullanıcı ID'si" });
            }

            try
            {
                var user = await _userManager.FindByIdAsync(id);
                if (user == null)
                {
                    return Json(new { success = false, message = "Kullanıcı bulunamadı" });
                }

                user.IsActive = !user.IsActive;
                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    var status = user.IsActive ? "aktif" : "pasif";
                    return Json(new { success = true, message = $"Kullanıcı {status} duruma getirildi", isActive = user.IsActive });
                }

                return Json(new { success = false, message = "Durum güncellenirken hata oluştu" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling user status {UserId}", id);
                return Json(new { success = false, message = "Beklenmeyen bir hata oluştu" });
            }
        }

        /// <summary>
        /// AJAX Kullanıcı arama - Instagram benzeri dinamik arama
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> SearchUsers(string term)
        {
            if (string.IsNullOrWhiteSpace(term) || term.Length < 2)
            {
                return Json(new { success = false, message = "En az 2 karakter girin" });
            }

            try
            {
                _logger.LogInformation("🔍 User search term: {SearchTerm}", term);

                var users = await _userManager.Users
                    .Where(u => u.IsActive && 
                               (u.FullName.Contains(term) || 
                                u.UserName.Contains(term) || 
                                u.Email.Contains(term)))
                    .OrderBy(u => u.FullName)
                    .Take(10) // Limit to 10 results for performance
                    .ToListAsync();

                var userResults = new List<object>();
                foreach (var user in users)
                {
                    var roles = await _userManager.GetRolesAsync(user);
                    userResults.Add(new
                    {
                        id = user.Id,
                        userName = user.UserName,
                        fullName = user.FullName,
                        email = user.Email,
                        phoneNumber = user.PhoneNumber ?? "",
                        role = roles.FirstOrDefault() ?? "Standard",
                        isActive = user.IsActive,
                        avatar = user.FullName?.Substring(0, 1).ToUpper() ?? "U",
                        lastLoginDate = user.LastLoginDate?.ToString("dd.MM.yyyy") ?? "Henüz giriş yapmamış"
                    });
                }

                return Json(new 
                { 
                    success = true, 
                    users = userResults,
                    count = userResults.Count,
                    searchTerm = term
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching users with term: {SearchTerm}", term);
                return Json(new { success = false, message = "Arama sırasında hata oluştu" });
            }
        }

        /// <summary>
        /// Kullanıcı detay görüntüleme
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            var roles = await _userManager.GetRolesAsync(user);

            var model = new UserViewModel
            {
                User = user,
                Roles = roles.ToList()
            };

            return View(model);
        }

        #region Private Methods

        /// <summary>
        /// Roller listesini model'e yükler
        /// </summary>
        private async Task PopulateRolesAsync(dynamic model)
        {
            var roles = await _roleManager.Roles.ToListAsync();
            if (model is CreateUserViewModel createModel)
            {
                createModel.AvailableRoles = roles.Select(r => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = r.Name,
                    Text = r.Name
                }).ToList();
            }
            else if (model is EditUserViewModel editModel)
            {
                editModel.AvailableRoles = roles.Select(r => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = r.Name,
                    Text = r.Name,
                    Selected = r.Name == editModel.SelectedRole
                }).ToList();
            }
        }

        /// <summary>
        /// Diagnostic metodu - Veritabanı durumunu kontrol eder
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> DiagnosticCheck()
        {
            try
            {
                var diagnostics = new
                {
                    TotalUsersInDb = await _userManager.Users.CountAsync(),
                    ActiveUsers = await _userManager.Users.Where(u => u.IsActive).CountAsync(),
                    InactiveUsers = await _userManager.Users.Where(u => !u.IsActive).CountAsync(),
                    AdminUsers = await _userManager.Users.Where(u => u.UserRole == "Admin").CountAsync(),
                    YetkiliUsers = await _userManager.Users.Where(u => u.UserRole == "Yetkili").CountAsync(),
                    StandardUsers = await _userManager.Users.Where(u => u.UserRole == "Standard").CountAsync(),
                    UsersWithRoles = await (from user in _userManager.Users
                                           join userRole in _context.UserRoles on user.Id equals userRole.UserId
                                           select user.Id).Distinct().CountAsync(),
                    AllUsers = await _userManager.Users.Select(u => new { 
                        u.Id, 
                        u.UserName, 
                        u.FullName, 
                        u.Email, 
                        u.IsActive, 
                        u.UserRole, 
                        u.CreatedAt 
                    }).ToListAsync()
                };

                _logger.LogInformation("Diagnostic Check - Toplam Kullanıcı: {Total}, Aktif: {Active}, Admin: {Admin}", 
                    diagnostics.TotalUsersInDb, diagnostics.ActiveUsers, diagnostics.AdminUsers);

                return Json(diagnostics);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Diagnostic check failed");
                return Json(new { error = ex.Message });
            }
        }

        /// <summary>
        /// Kullanıcı listesini yeniden yükle (cache bypass)
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RefreshUserList()
        {
            try
            {
                _logger.LogInformation("Kullanıcı listesi yenileniyor...");
                
                // Context'i yeniden oluştur
                using var scope = HttpContext.RequestServices.CreateScope();
                var freshUserManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
                
                var userCount = await freshUserManager.Users.CountAsync();
                _logger.LogInformation("Yenilenen listede {Count} kullanıcı bulundu", userCount);
                
                TempData["SuccessMessage"] = $"Kullanıcı listesi yenilendi. Toplam {userCount} kullanıcı bulundu.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Kullanıcı listesi yenilenemedi");
                TempData["ErrorMessage"] = "Kullanıcı listesi yenilenemedi: " + ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        #endregion
    }

    #region ViewModels

    /// <summary>
    /// Kullanıcı görüntüleme model'i
    /// </summary>
    public class UserViewModel
    {
        public User User { get; set; } = null!;
        public List<string> Roles { get; set; } = new();
    }

    /// <summary>
    /// Yeni kullanıcı oluşturma model'i
    /// </summary>
    public class CreateUserViewModel
    {
        [Required(ErrorMessage = "Kullanıcı adı zorunludur")]
        [StringLength(50, ErrorMessage = "Kullanıcı adı en fazla 50 karakter olabilir")]
        public string UserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email zorunludur")]
        [EmailAddress(ErrorMessage = "Geçerli bir email adresi girin")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ad Soyad zorunludur")]
        [StringLength(100, ErrorMessage = "Ad Soyad en fazla 100 karakter olabilir")]
        public string FullName { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Geçerli bir telefon numarası girin")]
        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = "Şifre zorunludur")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalıdır")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre tekrarı zorunludur")]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Şifreler eşleşmiyor")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Rol seçimi zorunludur")]
        public string SelectedRole { get; set; } = string.Empty;

        public List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> AvailableRoles { get; set; } = new();
    }

    /// <summary>
    /// Kullanıcı düzenleme model'i
    /// </summary>
    public class EditUserViewModel
    {
        public string Id { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kullanıcı adı zorunludur")]
        [StringLength(50, ErrorMessage = "Kullanıcı adı en fazla 50 karakter olabilir")]
        public string UserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email zorunludur")]
        [EmailAddress(ErrorMessage = "Geçerli bir email adresi girin")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Ad Soyad zorunludur")]
        [StringLength(100, ErrorMessage = "Ad Soyad en fazla 100 karakter olabilir")]
        public string FullName { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Geçerli bir telefon numarası girin")]
        public string? PhoneNumber { get; set; }

        [StringLength(100, MinimumLength = 6, ErrorMessage = "Şifre en az 6 karakter olmalıdır")]
        [DataType(DataType.Password)]
        public string? NewPassword { get; set; }

        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "Şifreler eşleşmiyor")]
        public string? ConfirmNewPassword { get; set; }

        public bool IsActive { get; set; } = true;

        [Required(ErrorMessage = "Rol seçimi zorunludur")]
        public string SelectedRole { get; set; } = string.Empty;

        public List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> AvailableRoles { get; set; } = new();
    }

    #endregion
}
