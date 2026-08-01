using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TicketManagement.Business.Services;
using TicketManagement.Data.UnitOfWork;
using TicketManagement.Models.Entities;

namespace TicketManagement.UI.Controllers
{
    /// <summary>
    /// Ana dashboard controller'ı
    /// Giriş yaptıktan sonra kullanıcıların göreceği ana sayfa
    /// </summary>
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly IDashboardService _dashboardService;
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<DashboardController> _logger;

        public DashboardController(
            IDashboardService dashboardService,
            IUnitOfWork unitOfWork, 
            UserManager<User> userManager,
            ILogger<DashboardController> logger)
        {
            _dashboardService = dashboardService;
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _logger = logger;
        }

        /// <summary>
        /// Dashboard ana sayfası
        /// Kullanıcının rolüne göre farklı içerik gösterir
        /// </summary>
        public async Task<IActionResult> Index()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var userRole = User.IsInRole("Admin") ? "Admin" : 
                          (User.IsInRole("Yetkili") ? "Yetkili" : "Standard");

            // Dashboard istatistiklerini yeni servis ile çek
            var dashboardStats = await _dashboardService.GetDashboardStatsAsync(currentUser.Id, userRole);
            var recentRequests = await _dashboardService.GetRecentRequestsAsync(5, 0);
            var overdueRequests = await _dashboardService.GetOverdueRequestsAsync(5, 0);
            var timedOutRequests = await _dashboardService.GetTimedOutRequestsAsync(5, 0);

            // Total counts for pagination
            var totalRecentCount = await _dashboardService.GetRecentRequestsCountAsync();
            var totalOverdueCount = await _dashboardService.GetOverdueRequestsCountAsync();
            var totalTimedOutCount = await _dashboardService.GetTimedOutRequestsCountAsync();

            // Dashboard istatistiklerini hazırla
            var model = new DashboardViewModel
            {
                CurrentUser = currentUser,
                IsAdmin = currentUser.UserRole == "Admin",
                IsYetkili = currentUser.UserRole == "Yetkili" || currentUser.UserRole == "Admin",
                Stats = dashboardStats,
                RecentRequests = recentRequests,
                OverdueRequests = overdueRequests,
                TimedOutRequests = timedOutRequests,
                UserRole = userRole,
                TotalRecentRequestsCount = totalRecentCount,
                TotalOverdueRequestsCount = totalOverdueCount,
                TotalTimedOutRequestsCount = totalTimedOutCount
            };

            // Ek kullanıcı istatistikleri (Admin için)
            if (model.IsAdmin)
            {
                var allUsers = _unitOfWork.UserRepository.GetAll().ToList();
                model.TotalUsers = allUsers.Count;
                model.ActiveUsers = allUsers.Count(u => u.IsActive);
                model.AdminUsers = allUsers.Count(u => u.UserRole == "Admin");
                model.YetkiliUsers = allUsers.Count(u => u.UserRole == "Yetkili");
                model.StandardUsers = allUsers.Count(u => u.UserRole == "Standard");
            }

            // Atanmış görevler
            var allRequests = _unitOfWork.RequestRepository.GetAll().ToList();
            var assignedRequests = allRequests.Where(r => r.AssignedToId == currentUser.Id).ToList();
            model.MyAssignedRequests = assignedRequests.Count;
            model.MyPendingTasks = assignedRequests.Count(r => 
                r.Status == "Onaylandi" || r.Status == "IslemeAlindi");

            // Yakında süresi dolacak emirler (24 saat içinde) - eski kod ile uyumluluk için
            model.ExpiringSoonRequests = allRequests.Count(r => 
                r.ExpirationDate.HasValue && 
                r.ExpirationDate <= DateTime.Now.AddHours(24) && 
                r.ExpirationDate > DateTime.Now &&
                r.Status != "Bitti" && 
                r.Status != "Iptal");

            return View(model);
        }

        /// <summary>
        /// Hızlı istatistikler API (AJAX için)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetQuickStats()
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return Unauthorized();
            }

            var isYetkili = currentUser.UserRole == "Yetkili" || currentUser.UserRole == "Admin";
            
            if (isYetkili)
            {
                var allRequests = _unitOfWork.RequestRepository.GetAll().ToList();
                var stats = new
                {
                    total = allRequests.Count,
                    pending = allRequests.Count(r => r.Status == "Bekliyor"),
                    inProgress = allRequests.Count(r => r.Status == "IslemeAlindi"),
                    completed = allRequests.Count(r => r.Status == "Bitti"),
                    overdue = allRequests.Count(r => 
                        r.ExpirationDate.HasValue && 
                        r.ExpirationDate < DateTime.Now && 
                        r.Status != "Bitti" && 
                        r.Status != "Iptal")
                };
                return Json(stats);
            }
            else
            {
                var userRequests = _unitOfWork.RequestRepository
                    .GetWhere(r => r.CreatedById == currentUser.Id)
                    .ToList();

                var stats = new
                {
                    total = userRequests.Count,
                    pending = userRequests.Count(r => r.Status == "Bekliyor"),
                    inProgress = userRequests.Count(r => r.Status == "IslemeAlindi"),
                    completed = userRequests.Count(r => r.Status == "Bitti")
                };
                return Json(stats);
            }
        }

        /// <summary>
        /// Talep trend verisini JSON olarak döner (Chart.js için)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetRequestTrendData(int days = 30)
        {
            try
            {
                var data = await _dashboardService.GetRequestTrendDataAsync(days);
                return Json(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting request trend data");
                return Json(new { error = "Veri alınamadı" });
            }
        }

        /// <summary>
        /// Statü dağılım verisini JSON olarak döner (Chart.js için)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetStatusDistributionData()
        {
            try
            {
                var data = await _dashboardService.GetStatusDistributionAsync();
                return Json(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting status distribution data");
                return Json(new { error = "Veri alınamadı" });
            }
        }

        /// <summary>
        /// Öncelik dağılım verisini JSON olarak döner (Chart.js için)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetPriorityDistributionData()
        {
            try
            {
                var data = await _dashboardService.GetPriorityDistributionAsync();
                return Json(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting priority distribution data");
                return Json(new { error = "Veri alınamadı" });
            }
        }

        /// <summary>
        /// En aktif kullanıcıları getirir
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetTopUsers(int count = 5)
        {
            try
            {
                var users = await _dashboardService.GetTopUsersAsync(count);
                return Json(users);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting top users");
                return Json(new { error = "Veri alınamadı" });
            }
        }

        /// <summary>
        /// Aylık performans raporu
        /// </summary>
        [HttpGet]
        [Authorize(Roles = "Admin,Yetkili")]
        public async Task<IActionResult> MonthlyReport(int month, int year)
        {
            try
            {
                if (month < 1 || month > 12 || year < 2020 || year > DateTime.Now.Year + 1)
                {
                    TempData["ErrorMessage"] = "Geçersiz ay/yıl parametresi.";
                    return RedirectToAction("Index");
                }

                // Redirect to Report controller
                return RedirectToAction("Monthly", "Report", new { year = year, month = month });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting monthly report for {Month}/{Year}", month, year);
                TempData["ErrorMessage"] = "Rapor oluşturulurken hata oluştu.";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Yıllık özet raporu
        /// </summary>
        [HttpGet]
        [Authorize(Roles = "Admin,Yetkili")]
        public async Task<IActionResult> YearlyReport(int year)
        {
            try
            {
                if (year < 2020 || year > DateTime.Now.Year + 1)
                {
                    TempData["ErrorMessage"] = "Geçersiz yıl parametresi.";
                    return RedirectToAction("Index");
                }

                // Redirect to Report controller
                return RedirectToAction("Yearly", "Report", new { year = year });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting yearly report for {Year}", year);
                TempData["ErrorMessage"] = "Rapor oluşturulurken hata oluştu.";
                return RedirectToAction("Index");
            }
        }

        /// <summary>
        /// Son talepler - AJAX endpoint (Pagination desteği ile)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetRecentRequests(int skip = 0, int take = 10)
        {
            try
            {
                var requests = await _dashboardService.GetRecentRequestsAsync(take, skip);
                var totalCount = await _dashboardService.GetRecentRequestsCountAsync();
                
                var result = requests.Select(r => new {
                    id = r.RequestId,
                    title = r.Title,
                    status = r.Status,
                    statusDisplay = GetStatusDisplay(r.Status),
                    createdBy = r.CreatedBy?.FullName ?? "Bilinmiyor",
                    createDate = r.CreateDate.ToString("dd.MM.yyyy HH:mm"),
                    detailsUrl = Url.Action("Details", "Request", new { id = r.RequestId })
                }).ToList();

                return Json(new { 
                    success = true, 
                    data = result, 
                    total = totalCount,
                    hasMore = (skip + take) < totalCount 
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting recent requests");
                return Json(new { success = false, message = "Veriler yüklenirken hata oluştu" });
            }
        }

        /// <summary>
        /// Geciken talepler - AJAX endpoint (Pagination desteği ile)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetOverdueRequests(int skip = 0, int take = 10)
        {
            try
            {
                var requests = await _dashboardService.GetOverdueRequestsAsync(take, skip);
                var totalCount = await _dashboardService.GetOverdueRequestsCountAsync();
                
                var result = requests.Select(r => new {
                    id = r.RequestId,
                    title = r.Title,
                    status = r.Status,
                    statusDisplay = GetStatusDisplay(r.Status),
                    createdBy = r.CreatedBy?.FullName ?? "Bilinmiyor",
                    createDate = r.CreateDate.ToString("dd.MM.yyyy"),
                    expirationDate = r.ExpirationDate?.ToString("dd.MM.yyyy") ?? "",
                    daysOverdue = r.ExpirationDate.HasValue ? (DateTime.Now - r.ExpirationDate.Value).Days : 0,
                    detailsUrl = Url.Action("Details", "Request", new { id = r.RequestId })
                }).ToList();

                return Json(new { 
                    success = true, 
                    data = result, 
                    total = totalCount,
                    hasMore = (skip + take) < totalCount 
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting overdue requests");
                return Json(new { success = false, message = "Veriler yüklenirken hata oluştu" });
            }
        }

        /// <summary>
        /// Zaman aşımı talepler - AJAX endpoint (Pagination desteği ile)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetTimedOutRequests(int skip = 0, int take = 10)
        {
            try
            {
                var requests = await _dashboardService.GetTimedOutRequestsAsync(take, skip);
                var totalCount = await _dashboardService.GetTimedOutRequestsCountAsync();
                
                var result = requests.Select(r => new {
                    id = r.RequestId,
                    title = r.Title,
                    status = r.Status,
                    statusDisplay = GetStatusDisplay(r.Status),
                    createdBy = r.CreatedBy?.FullName ?? "Bilinmiyor",
                    createDate = r.CreateDate.ToString("dd.MM.yyyy"),
                    estimatedDuration = r.EstimatedDuration ?? 0,
                    detailsUrl = Url.Action("Details", "Request", new { id = r.RequestId })
                }).ToList();

                return Json(new { 
                    success = true, 
                    data = result, 
                    total = totalCount,
                    hasMore = (skip + take) < totalCount 
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting timed out requests");
                return Json(new { success = false, message = "Veriler yüklenirken hata oluştu" });
            }
        }

        #region Helper Methods
        
        /// <summary>
        /// Status display metni
        /// </summary>
        private string GetStatusDisplay(string status)
        {
            return status switch
            {
                "Bekliyor" => "Bekliyor",
                "Onaylandi" => "Onaylandı",
                "IslemeAlindi" => "İşlemde",
                "Bitti" => "Tamamlandı",
                "Iptal" => "İptal Edildi",
                _ => status
            };
        }

        #endregion
    }

    /// <summary>
    /// Dashboard View Model
    /// </summary>
    public class DashboardViewModel
    {
        public User CurrentUser { get; set; } = null!;
        public bool IsAdmin { get; set; }
        public bool IsYetkili { get; set; }
        public string UserRole { get; set; } = string.Empty;

        // Yeni Dashboard Service verisi
        public DashboardStats Stats { get; set; } = new();

        // Listeler
        public List<Request> RecentRequests { get; set; } = new();
        public List<Request> OverdueRequests { get; set; } = new();
        public List<Request> TimedOutRequests { get; set; } = new();

        // Backward compatibility için eski property'ler
        public int TotalRequests => Stats.TotalRequests;
        public int PendingRequests => Stats.PendingRequests;
        public int InProgressRequests => Stats.InProgressRequests;
        public int CompletedRequests => Stats.CompletedRequests;
        public int OverdueRequestsCount => Stats.OverdueRequests;
        
        // Eski kodla uyumluluk için kalıyor
        public int ApprovedRequests { get; set; }
        public int CancelledRequests { get; set; }
        public int ExpiringSoonRequests { get; set; }

        // Kullanıcı istatistikleri (Admin için)
        public int TotalUsers { get; set; }
        public int ActiveUsers { get; set; }
        public int AdminUsers { get; set; }
        public int YetkiliUsers { get; set; }
        public int StandardUsers { get; set; }

        // Atanmış görevler
        public int MyAssignedRequests { get; set; }
        public int MyPendingTasks { get; set; }

        // Pagination için total count'lar
        public int TotalRecentRequestsCount { get; set; }
        public int TotalOverdueRequestsCount { get; set; }
        public int TotalTimedOutRequestsCount { get; set; }
    }
}
