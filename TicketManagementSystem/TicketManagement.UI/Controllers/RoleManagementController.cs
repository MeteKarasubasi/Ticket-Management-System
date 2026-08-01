using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using TicketManagement.Models.Entities;

namespace TicketManagement.UI.Controllers
{
    /// <summary>
    /// Rol yönetimi controller'ı
    /// Admin kullanıcıların sistem rollerini yönetmesini sağlar
    /// </summary>
    [Authorize(Roles = "Admin")]
    public class RoleManagementController : Controller
    {
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<RoleManagementController> _logger;

        public RoleManagementController(
            RoleManager<IdentityRole> roleManager,
            UserManager<User> userManager,
            ILogger<RoleManagementController> logger)
        {
            _roleManager = roleManager;
            _userManager = userManager;
            _logger = logger;
        }

        /// <summary>
        /// Rol listesi sayfası
        /// </summary>
        public async Task<IActionResult> Index()
        {
            try
            {
                var roles = await _roleManager.Roles.ToListAsync();
                var roleViewModels = new List<RoleViewModel>();

                foreach (var role in roles)
                {
                    var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name!);
                    roleViewModels.Add(new RoleViewModel
                    {
                        Role = role,
                        UserCount = usersInRole.Count,
                        Users = usersInRole.Take(5).ToList() // İlk 5 kullanıcıyı göster
                    });
                }

                return View(roleViewModels);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading roles");
                TempData["ErrorMessage"] = "Roller yüklenirken hata oluştu.";
                return View(new List<RoleViewModel>());
            }
        }

        /// <summary>
        /// Yeni rol ekleme sayfası
        /// </summary>
        [HttpGet]
        public IActionResult Create()
        {
            return View(new CreateRoleViewModel());
        }

        /// <summary>
        /// Yeni rol ekleme işlemi
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateRoleViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var roleExists = await _roleManager.RoleExistsAsync(model.RoleName);
                if (roleExists)
                {
                    ModelState.AddModelError("RoleName", "Bu rol adı zaten mevcut.");
                    return View(model);
                }

                var role = new IdentityRole
                {
                    Name = model.RoleName,
                    NormalizedName = model.RoleName.ToUpper()
                };

                var result = await _roleManager.CreateAsync(role);

                if (result.Succeeded)
                {
                    _logger.LogInformation("Yeni rol oluşturuldu: {RoleName}", model.RoleName);
                    TempData["SuccessMessage"] = $"'{model.RoleName}' rolü başarıyla oluşturuldu.";
                    return RedirectToAction(nameof(Index));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating role {RoleName}", model.RoleName);
                ModelState.AddModelError(string.Empty, "Rol oluşturulurken hata oluştu.");
            }

            return View(model);
        }

        /// <summary>
        /// Rol düzenleme sayfası
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return NotFound();
            }

            var role = await _roleManager.FindByIdAsync(id);
            if (role == null)
            {
                return NotFound();
            }

            var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name!);
            var allUsers = await _userManager.Users.ToListAsync();

            var model = new EditRoleViewModel
            {
                RoleId = role.Id,
                RoleName = role.Name!,
                UsersInRole = usersInRole.Select(u => new UserInRoleViewModel
                {
                    UserId = u.Id,
                    UserName = u.UserName!,
                    FullName = u.FullName,
                    IsInRole = true
                }).ToList(),
                UsersNotInRole = allUsers
                    .Where(u => !usersInRole.Contains(u))
                    .Select(u => new UserInRoleViewModel
                    {
                        UserId = u.Id,
                        UserName = u.UserName!,
                        FullName = u.FullName,
                        IsInRole = false
                    }).ToList()
            };

            return View(model);
        }

        /// <summary>
        /// Rol düzenleme işlemi
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditRoleViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                var role = await _roleManager.FindByIdAsync(model.RoleId);
                if (role == null)
                {
                    return NotFound();
                }

                // Rol adını güncelle
                if (role.Name != model.RoleName)
                {
                    var roleExists = await _roleManager.RoleExistsAsync(model.RoleName);
                    if (roleExists)
                    {
                        ModelState.AddModelError("RoleName", "Bu rol adı zaten mevcut.");
                        model = await LoadEditViewModel(model);
                        return View(model);
                    }

                    role.Name = model.RoleName;
                    role.NormalizedName = model.RoleName.ToUpper();
                    
                    var updateResult = await _roleManager.UpdateAsync(role);
                    if (!updateResult.Succeeded)
                    {
                        foreach (var error in updateResult.Errors)
                        {
                            ModelState.AddModelError(string.Empty, error.Description);
                        }
                        model = await LoadEditViewModel(model);
                        return View(model);
                    }
                }

                TempData["SuccessMessage"] = "Rol başarıyla güncellendi.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating role {RoleId}", model.RoleId);
                ModelState.AddModelError(string.Empty, "Rol güncellenirken hata oluştu.");
                model = await LoadEditViewModel(model);
                return View(model);
            }
        }

        /// <summary>
        /// Kullanıcıyı role ekleme/çıkarma
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleUserRole(string roleId, string userId, bool addToRole)
        {
            try
            {
                var role = await _roleManager.FindByIdAsync(roleId);
                var user = await _userManager.FindByIdAsync(userId);

                if (role == null || user == null)
                {
                    return Json(new { success = false, message = "Rol veya kullanıcı bulunamadı." });
                }

                IdentityResult result;
                string message;

                if (addToRole)
                {
                    result = await _userManager.AddToRoleAsync(user, role.Name!);
                    message = $"{user.FullName} kullanıcısı {role.Name} rolüne eklendi.";
                }
                else
                {
                    result = await _userManager.RemoveFromRoleAsync(user, role.Name!);
                    message = $"{user.FullName} kullanıcısı {role.Name} rolünden çıkarıldı.";
                }

                if (result.Succeeded)
                {
                    _logger.LogInformation("User {UserId} role {RoleName} {Action}", 
                        userId, role.Name, addToRole ? "added" : "removed");
                    return Json(new { success = true, message = message });
                }

                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                return Json(new { success = false, message = $"İşlem başarısız: {errors}" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling user role");
                return Json(new { success = false, message = "Beklenmeyen bir hata oluştu." });
            }
        }

        /// <summary>
        /// Rol silme işlemi
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return Json(new { success = false, message = "Geçersiz rol ID'si" });
            }

            try
            {
                var role = await _roleManager.FindByIdAsync(id);
                if (role == null)
                {
                    return Json(new { success = false, message = "Rol bulunamadı" });
                }

                // Sistem rolleri silinemez
                if (role.Name == "Admin" || role.Name == "Yetkili" || role.Name == "Standard")
                {
                    return Json(new { success = false, message = "Sistem rolleri silinemez" });
                }

                // Role atanmış kullanıcı var mı kontrol et
                var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name!);
                if (usersInRole.Any())
                {
                    return Json(new { success = false, message = $"Bu role atanmış {usersInRole.Count} kullanıcı var. Önce kullanıcıları başka rollere taşıyın." });
                }

                var result = await _roleManager.DeleteAsync(role);

                if (result.Succeeded)
                {
                    _logger.LogInformation("Rol silindi: {RoleName}", role.Name);
                    return Json(new { success = true, message = $"'{role.Name}' rolü başarıyla silindi" });
                }

                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                return Json(new { success = false, message = $"Rol silinirken hata: {errors}" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting role {RoleId}", id);
                return Json(new { success = false, message = "Beklenmeyen bir hata oluştu" });
            }
        }

        #region Private Methods

        private async Task<EditRoleViewModel> LoadEditViewModel(EditRoleViewModel model)
        {
            var role = await _roleManager.FindByIdAsync(model.RoleId);
            if (role != null)
            {
                var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name!);
                var allUsers = await _userManager.Users.ToListAsync();

                model.UsersInRole = usersInRole.Select(u => new UserInRoleViewModel
                {
                    UserId = u.Id,
                    UserName = u.UserName!,
                    FullName = u.FullName,
                    IsInRole = true
                }).ToList();

                model.UsersNotInRole = allUsers
                    .Where(u => !usersInRole.Contains(u))
                    .Select(u => new UserInRoleViewModel
                    {
                        UserId = u.Id,
                        UserName = u.UserName!,
                        FullName = u.FullName,
                        IsInRole = false
                    }).ToList();
            }

            return model;
        }

        #endregion
    }

    #region ViewModels

    public class RoleViewModel
    {
        public IdentityRole Role { get; set; } = null!;
        public int UserCount { get; set; }
        public List<User> Users { get; set; } = new();
    }

    public class CreateRoleViewModel
    {
        [Required(ErrorMessage = "Rol adı zorunludur")]
        [StringLength(50, ErrorMessage = "Rol adı en fazla 50 karakter olabilir")]
        [Display(Name = "Rol Adı")]
        public string RoleName { get; set; } = string.Empty;

        [StringLength(200, ErrorMessage = "Açıklama en fazla 200 karakter olabilir")]
        [Display(Name = "Açıklama")]
        public string? Description { get; set; }
    }

    public class EditRoleViewModel
    {
        public string RoleId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Rol adı zorunludur")]
        [StringLength(50, ErrorMessage = "Rol adı en fazla 50 karakter olabilir")]
        [Display(Name = "Rol Adı")]
        public string RoleName { get; set; } = string.Empty;

        public List<UserInRoleViewModel> UsersInRole { get; set; } = new();
        public List<UserInRoleViewModel> UsersNotInRole { get; set; } = new();
    }

    public class UserInRoleViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public bool IsInRole { get; set; }
    }

    #endregion
}
