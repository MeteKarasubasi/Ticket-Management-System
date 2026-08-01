using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TicketManagement.Models.Entities;

namespace TicketManagement.UI.Controllers
{
    /// <summary>
    /// Kullanıcı kimlik doğrulama işlemlerini yöneten controller
    /// Login, logout, register işlemleri
    /// </summary>
    public class AccountController : Controller
    {
        private readonly UserManager<User> _userManager;
        private readonly SignInManager<User> _signInManager;
        private readonly ILogger<AccountController> _logger;

        public AccountController(
            UserManager<User> userManager, 
            SignInManager<User> signInManager,
            ILogger<AccountController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _logger = logger;
        }

        /// <summary>
        /// Login sayfasını gösterir
        /// </summary>
        /// <param name="returnUrl">Giriş sonrası dönülecek URL</param>
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            // Zaten giriş yapmışsa dashboard'a yönlendir
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Dashboard");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        /// <summary>
        /// Login işlemini gerçekleştirir
        /// </summary>
        /// <param name="model">Login bilgileri</param>
        /// <param name="returnUrl">Dönülecek URL</param>
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            
            if (ModelState.IsValid)
            {
                // Kullanıcıyı email veya username ile ara
                var user = await _userManager.FindByEmailAsync(model.EmailOrUsername) 
                          ?? await _userManager.FindByNameAsync(model.EmailOrUsername);

                if (user != null)
                {
                    // Kullanıcı aktif mi kontrol et
                    if (!user.IsActive)
                    {
                        ModelState.AddModelError(string.Empty, "Hesabınız devre dışı bırakıldı. Lütfen yöneticinizle iletişime geçin.");
                        return View(model);
                    }

                    // Giriş işlemini gerçekleştir
                    var result = await _signInManager.PasswordSignInAsync(
                        user.UserName!, 
                        model.Password, 
                        model.RememberMe, 
                        lockoutOnFailure: true);

                    if (result.Succeeded)
                    {
                        _logger.LogInformation($"Kullanıcı giriş yaptı: {user.UserName}");
                        
                        // Son giriş tarihini güncelle
                        user.LastLoginDate = DateTime.Now;
                        await _userManager.UpdateAsync(user);

                        // Dönülecek URL varsa oraya, yoksa dashboard'a git
                        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                        {
                            return Redirect(returnUrl);
                        }
                        return RedirectToAction("Index", "Dashboard");
                    }
                    
                    if (result.IsLockedOut)
                    {
                        _logger.LogWarning($"Kullanıcı hesabı kilitlendi: {user.UserName}");
                        ModelState.AddModelError(string.Empty, "Hesabınız çok fazla başarısız giriş denemesi nedeniyle geçici olarak kilitlendi.");
                    }
                    else
                    {
                        ModelState.AddModelError(string.Empty, "Geçersiz giriş bilgileri.");
                    }
                }
                else
                {
                    ModelState.AddModelError(string.Empty, "Geçersiz giriş bilgileri.");
                }
            }

            return View(model);
        }

        /// <summary>
        /// Logout işlemini gerçekleştirir
        /// </summary>
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            var userName = User.Identity?.Name;
            await _signInManager.SignOutAsync();
            _logger.LogInformation($"Kullanıcı çıkış yaptı: {userName}");
            
            return RedirectToAction("Index", "Home");
        }

        /// <summary>
        /// Erişim reddedildi sayfası
        /// </summary>
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        /// <summary>
        /// Kullanıcı profili sayfası
        /// </summary>
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            var model = new UserProfileViewModel
            {
                Id = user.Id,
                UserName = user.UserName!,
                Email = user.Email!,
                FullName = user.FullName,
                UserRole = user.UserRole,
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt,
                LastLoginDate = user.LastLoginDate
            };

            return View(model);
        }

        /// <summary>
        /// Profil güncelleme işlemi
        /// </summary>
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(UserProfileViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                {
                    // Sadece FullName güncellenebilir
                    user.FullName = model.FullName;
                    
                    var result = await _userManager.UpdateAsync(user);
                    
                    if (result.Succeeded)
                    {
                        TempData["SuccessMessage"] = "Profiliniz başarıyla güncellendi.";
                        return RedirectToAction("Profile");
                    }
                    
                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }
                else
                {
                    TempData["ErrorMessage"] = "Kullanıcı bulunamadı.";
                }
            }

            return View("Profile", model);
        }

        /// <summary>
        /// Şifre değiştirme sayfası
        /// </summary>
        [HttpGet]
        [Authorize]
        public IActionResult ChangePassword()
        {
            return View();
        }

        /// <summary>
        /// Şifre değiştirme işlemi
        /// </summary>
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                {
                    var result = await _userManager.ChangePasswordAsync(user, model.OldPassword, model.NewPassword);
                    
                    if (result.Succeeded)
                    {
                        await _signInManager.RefreshSignInAsync(user);
                        TempData["SuccessMessage"] = "Şifreniz başarıyla değiştirildi.";
                        return RedirectToAction("Profile");
                    }
                    
                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }
                else
                {
                    ModelState.AddModelError(string.Empty, "Kullanıcı bulunamadı.");
                }
            }
            
            return View(model);
        }
    }

    /// <summary>
    /// Login View Model
    /// </summary>
    public class LoginViewModel
    {
        public string EmailOrUsername { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public bool RememberMe { get; set; }
    }

    /// <summary>
    /// Kullanıcı profil View Model
    /// </summary>
    public class UserProfileViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string UserRole { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLoginDate { get; set; }
    }

    /// <summary>
    /// Şifre değiştirme View Model
    /// </summary>
    public class ChangePasswordViewModel
    {
        public string OldPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
