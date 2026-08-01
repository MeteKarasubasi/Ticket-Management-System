using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TicketManagement.Business.Services;
using TicketManagement.Data.UnitOfWork;
using TicketManagement.Models.Entities;

namespace TicketManagement.UI.Controllers
{
    /// <summary>
    /// Raporlama Controller'ı
    /// Aylık ve yıllık raporlama işlemlerini yönetir
    /// </summary>
    [Authorize]
    public class ReportController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<User> _userManager;
        private readonly IDashboardService _dashboardService;
        private readonly ILogger<ReportController> _logger;

        public ReportController(
            IUnitOfWork unitOfWork,
            UserManager<User> userManager,
            IDashboardService dashboardService,
            ILogger<ReportController> logger)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _dashboardService = dashboardService;
            _logger = logger;
        }

        /// <summary>
        /// Aylık rapor sayfası
        /// </summary>
        public async Task<IActionResult> Monthly(int? year, int? month)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var selectedYear = year ?? DateTime.Now.Year;
            var selectedMonth = month ?? DateTime.Now.Month;

            var userRole = User.IsInRole("Admin") ? "Admin" : (User.IsInRole("Yetkili") ? "Yetkili" : "Standard");
            var isYetkili = User.IsInRole("Yetkili") || User.IsInRole("Admin");

            try
            {
                _logger.LogInformation("📊 Generating monthly report for {User} - Year: {Year}, Month: {Month}", 
                    currentUser.UserName, selectedYear, selectedMonth);

                var monthlyData = await _dashboardService.GetMonthlyPerformanceAsync(selectedMonth, selectedYear);
                
                ViewBag.SelectedYear = selectedYear;
                ViewBag.SelectedMonth = selectedMonth;
                ViewBag.MonthName = new DateTime(selectedYear, selectedMonth, 1).ToString("MMMM yyyy");
                ViewBag.UserRole = userRole;
                ViewBag.IsYetkili = isYetkili;
                ViewBag.CurrentUser = currentUser;

                return View(monthlyData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error generating monthly report for {User}", currentUser.UserName);
                TempData["ErrorMessage"] = "Aylık rapor oluşturulurken hata oluştu.";
                return RedirectToAction("Index", "Dashboard");
            }
        }

        /// <summary>
        /// Yıllık rapor sayfası
        /// </summary>
        public async Task<IActionResult> Yearly(int? year)
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var selectedYear = year ?? DateTime.Now.Year;
            var userRole = User.IsInRole("Admin") ? "Admin" : (User.IsInRole("Yetkili") ? "Yetkili" : "Standard");
            var isYetkili = User.IsInRole("Yetkili") || User.IsInRole("Admin");

            try
            {
                _logger.LogInformation("📈 Generating yearly report for {User} - Year: {Year}", 
                    currentUser.UserName, selectedYear);

                var yearlyData = await _dashboardService.GetYearlySummaryAsync(selectedYear);
                
                ViewBag.SelectedYear = selectedYear;
                ViewBag.UserRole = userRole;
                ViewBag.IsYetkili = isYetkili;
                ViewBag.CurrentUser = currentUser;

                return View(yearlyData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error generating yearly report for {User}", currentUser.UserName);
                TempData["ErrorMessage"] = "Yıllık rapor oluşturulurken hata oluştu.";
                return RedirectToAction("Index", "Dashboard");
            }
        }

        /// <summary>
        /// Aylık rapor API endpoint
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetMonthlyData(int year, int month)
        {
            try
            {
                var monthlyData = await _dashboardService.GetMonthlyPerformanceAsync(month, year);
                return Json(monthlyData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error fetching monthly data API");
                return BadRequest(new { error = "Aylık veri alınırken hata oluştu." });
            }
        }

        /// <summary>
        /// Yıllık rapor API endpoint
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetYearlyData(int year)
        {
            try
            {
                var yearlyData = await _dashboardService.GetYearlySummaryAsync(year);
                return Json(yearlyData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Error fetching yearly data API");
                return BadRequest(new { error = "Yıllık veri alınırken hata oluştu." });
            }
        }
    }
}
