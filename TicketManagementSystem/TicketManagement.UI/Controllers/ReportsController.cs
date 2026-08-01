using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TicketManagement.Business.Services;
using TicketManagement.Data.UnitOfWork;
using TicketManagement.Models.Entities;

namespace TicketManagement.UI.Controllers
{
    /// <summary>
    /// Raporlar controller'ı
    /// Sistem istatistikleri ve raporlarını yöneten controller
    /// </summary>
    [Authorize(Roles = "Admin,Yetkili")]
    public class ReportsController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<ReportsController> _logger;
        private readonly IDashboardService _dashboardService;

        public ReportsController(
            IUnitOfWork unitOfWork,
            UserManager<User> userManager,
            ILogger<ReportsController> logger,
            IDashboardService dashboardService)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _logger = logger;
            _dashboardService = dashboardService;
        }

        /// <summary>
        /// Ana raporlar sayfası
        /// </summary>
        public async Task<IActionResult> Index()
        {
            try
            {
                var model = new ReportsViewModel
                {
                    TotalRequests = await _unitOfWork.RequestRepository.GetAll().CountAsync(),
                    CompletedRequests = await _unitOfWork.RequestRepository.GetWhere(r => r.Status == "Bitti").CountAsync(),
                    PendingRequests = await _unitOfWork.RequestRepository.GetWhere(r => r.Status == "Bekliyor").CountAsync(),
                    InProgressRequests = await _unitOfWork.RequestRepository.GetWhere(r => r.Status == "IslemeAlindi").CountAsync(),
                    TotalUsers = await _userManager.Users.CountAsync(),
                    ActiveUsers = await _userManager.Users.Where(u => u.IsActive).CountAsync()
                };

                // Son 30 günün istatistikleri
                var thirtyDaysAgo = DateTime.Now.AddDays(-30);
                model.RequestsLast30Days = await _unitOfWork.RequestRepository
                    .GetWhere(r => r.CreateDate >= thirtyDaysAgo)
                    .CountAsync();

                // Aylık trendler
                model.MonthlyTrends = await GetMonthlyTrendsAsync();

                // Kullanıcı performansı
                model.UserPerformance = await GetUserPerformanceAsync();

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading reports");
                TempData["ErrorMessage"] = "Raporlar yüklenirken hata oluştu.";
                return View(new ReportsViewModel());
            }
        }

        /// <summary>
        /// Aylık rapor
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Monthly(int year = 0, int month = 0)
        {
            if (year == 0) year = DateTime.Now.Year;
            if (month == 0) month = DateTime.Now.Month;

            try
            {
                var startDate = new DateTime(year, month, 1);
                var endDate = startDate.AddMonths(1).AddDays(-1).AddHours(23).AddMinutes(59).AddSeconds(59); // Ayın son gününün sonuna kadar

                var model = new MonthlyReportViewModel
                {
                    Year = year,
                    Month = month,
                    MonthName = startDate.ToString("MMMM", new System.Globalization.CultureInfo("tr-TR")),
                    StartDate = startDate,
                    EndDate = endDate
                };

                // Aylık istatistikler
                var monthlyRequests = await _unitOfWork.RequestRepository
                    .GetWhere(r => r.CreateDate >= startDate && r.CreateDate <= endDate)
                    .ToListAsync();

                model.TotalRequests = monthlyRequests.Count;
                model.CompletedRequests = monthlyRequests.Count(r => r.Status == "Bitti");
                model.PendingRequests = monthlyRequests.Count(r => r.Status == "Bekliyor");
                model.InProgressRequests = monthlyRequests.Count(r => r.Status == "IslemeAlindi");
                model.CancelledRequests = monthlyRequests.Count(r => r.Status == "Iptal");

                // Günlük dağılım
                model.DailyDistribution = monthlyRequests
                    .GroupBy(r => r.CreateDate.Date)
                    .Select(g => new DailyRequestCount
                    {
                        Date = g.Key,
                        Count = g.Count()
                    })
                    .OrderBy(d => d.Date)
                    .ToList();

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading monthly report for {Year}-{Month}", year, month);
                TempData["ErrorMessage"] = "Aylık rapor yüklenirken hata oluştu.";
                return RedirectToAction(nameof(Index));
            }
        }

        /// <summary>
        /// Yıllık rapor
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Yearly(int year = 0)
        {
            if (year == 0) year = DateTime.Now.Year;

            try
            {
                var startDate = new DateTime(year, 1, 1);
                var endDate = new DateTime(year, 12, 31, 23, 59, 59); // Yılın son gününün sonuna kadar

                var model = new YearlyReportViewModel
                {
                    Year = year,
                    StartDate = startDate,
                    EndDate = endDate
                };

                // Yıllık istatistikler
                var yearlyRequests = await _unitOfWork.RequestRepository
                    .GetWhere(r => r.CreateDate >= startDate && r.CreateDate <= endDate)
                    .ToListAsync();

                model.TotalRequests = yearlyRequests.Count;
                model.CompletedRequests = yearlyRequests.Count(r => r.Status == "Bitti");
                model.PendingRequests = yearlyRequests.Count(r => r.Status == "Bekliyor");
                model.InProgressRequests = yearlyRequests.Count(r => r.Status == "IslemeAlindi");
                model.CancelledRequests = yearlyRequests.Count(r => r.Status == "Iptal");

                // Aylık dağılım
                model.MonthlyDistribution = yearlyRequests
                    .GroupBy(r => r.CreateDate.Month)
                    .Select(g => new MonthlyRequestCount
                    {
                        Month = g.Key,
                        MonthName = new DateTime(year, g.Key, 1).ToString("MMMM", new System.Globalization.CultureInfo("tr-TR")),
                        Count = g.Count()
                    })
                    .OrderBy(m => m.Month)
                    .ToList();

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading yearly report for {Year}", year);
                TempData["ErrorMessage"] = "Yıllık rapor yüklenirken hata oluştu.";
                return RedirectToAction(nameof(Index));
            }
        }

        /// <summary>
        /// Excel raporu indirme
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> ExportToExcel(string reportType = "monthly", int year = 0, int month = 0)
        {
            // Bu feature için ClosedXML veya EPPlus kütüphanesi eklenebilir
            // Şimdilik CSV formatında export ediyoruz
            
            try
            {
                if (year == 0) year = DateTime.Now.Year;
                if (month == 0) month = DateTime.Now.Month;

                var startDate = reportType == "yearly" 
                    ? new DateTime(year, 1, 1)
                    : new DateTime(year, month, 1);
                
                var endDate = reportType == "yearly"
                    ? new DateTime(year, 12, 31)
                    : startDate.AddMonths(1).AddDays(-1);

                var requests = await _unitOfWork.RequestRepository
                    .GetWhere(r => r.CreateDate >= startDate && r.CreateDate <= endDate)
                    .Include(r => r.CreatedBy)
                    .Include(r => r.AssignedTo)
                    .ToListAsync();

                var csv = GenerateCsvReport(requests);
                var fileName = $"rapor_{reportType}_{year}_{month:00}.csv";

                return File(System.Text.Encoding.UTF8.GetBytes(csv), "text/csv", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error exporting report to Excel");
                TempData["ErrorMessage"] = "Rapor indirme sırasında hata oluştu.";
                return RedirectToAction(nameof(Index));
            }
        }

        #region Private Methods

        private async Task<List<MonthlyTrend>> GetMonthlyTrendsAsync()
        {
            var trends = new List<MonthlyTrend>();
            var currentDate = DateTime.Now;

            for (int i = 11; i >= 0; i--)
            {
                var date = currentDate.AddMonths(-i);
                var startOfMonth = new DateTime(date.Year, date.Month, 1);
                var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);

                var count = await _unitOfWork.RequestRepository
                    .GetWhere(r => r.CreateDate >= startOfMonth && r.CreateDate <= endOfMonth)
                    .CountAsync();

                trends.Add(new MonthlyTrend
                {
                    Month = date.ToString("MMM yyyy", new System.Globalization.CultureInfo("tr-TR")),
                    RequestCount = count
                });
            }

            return trends;
        }

        private async Task<List<UserPerformance>> GetUserPerformanceAsync()
        {
            var thirtyDaysAgo = DateTime.Now.AddDays(-30);
            
            var userStats = await _unitOfWork.RequestRepository
                .GetWhere(r => r.CompletionDate >= thirtyDaysAgo && r.Status == "Bitti")
                .Include(r => r.AssignedTo)
                .GroupBy(r => r.AssignedTo)
                .Select(g => new UserPerformance
                {
                    UserName = g.Key != null ? g.Key.FullName : "Atanmamış",
                    CompletedRequests = g.Count(),
                    AverageCompletionDays = g.Average(r => r.CompletionDate.HasValue 
                        ? (r.CompletionDate.Value - r.CreateDate).TotalDays 
                        : 0)
                })
                .OrderByDescending(u => u.CompletedRequests)
                .Take(10)
                .ToListAsync();

            return userStats;
        }

        private string GenerateCsvReport(List<Request> requests)
        {
            var csv = new System.Text.StringBuilder();
            csv.AppendLine("Talep ID,Başlık,Durum,Oluşturan,Atanan,Oluşturma Tarihi,Tamamlanma Tarihi,Öncelik");

            foreach (var request in requests)
            {
                csv.AppendLine($"{request.RequestId}," +
                              $"\"{request.Title}\"," +
                              $"{request.Status}," +
                              $"\"{request.CreatedBy?.FullName}\"," +
                              $"\"{request.AssignedTo?.FullName}\"," +
                              $"{request.CreateDate:dd.MM.yyyy HH:mm}," +
                              $"{request.CompletionDate?.ToString("dd.MM.yyyy HH:mm")}," +
                              $"{request.Priority}");
            }

            return csv.ToString();
        }

        /// <summary>
        /// Raporlar için aylık trend verisi (12 ay)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetMonthlyTrendData()
        {
            try
            {
                var trends = new List<object>();
                var currentDate = DateTime.Now;

                for (int i = 11; i >= 0; i--)
                {
                    var date = currentDate.AddMonths(-i);
                    var startOfMonth = new DateTime(date.Year, date.Month, 1);
                    var endOfMonth = startOfMonth.AddMonths(1).AddDays(-1);

                    var count = await _unitOfWork.RequestRepository
                        .GetWhere(r => r.CreateDate >= startOfMonth && r.CreateDate <= endOfMonth)
                        .CountAsync();

                    trends.Add(new
                    {
                        month = date.ToString("MMM yyyy", new System.Globalization.CultureInfo("tr-TR")),
                        count = count
                    });
                }

                return Json(new
                {
                    labels = trends.Select(t => ((dynamic)t).month).ToArray(),
                    data = trends.Select(t => ((dynamic)t).count).ToArray()
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting monthly trend data for reports");
                return Json(new { error = "Veri alınamadı" });
            }
        }

        /// <summary>
        /// Raporlar için performans dağılım verisi
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetPerformanceDistributionData()
        {
            try
            {
                var data = await _dashboardService.GetStatusDistributionAsync();
                return Json(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting performance distribution data for reports");
                return Json(new { error = "Veri alınamadı" });
            }
        }

        /// <summary>
        /// Raporlar için öncelik dağılım verisi
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetPriorityReportData()
        {
            try
            {
                var data = await _dashboardService.GetPriorityDistributionAsync();
                return Json(data);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting priority report data");
                return Json(new { error = "Veri alınamadı" });
            }
        }

        #endregion
    }

    #region ViewModels

    public class ReportsViewModel
    {
        public int TotalRequests { get; set; }
        public int CompletedRequests { get; set; }
        public int PendingRequests { get; set; }
        public int InProgressRequests { get; set; }
        public int TotalUsers { get; set; }
        public int ActiveUsers { get; set; }
        public int RequestsLast30Days { get; set; }
        public List<MonthlyTrend> MonthlyTrends { get; set; } = new();
        public List<UserPerformance> UserPerformance { get; set; } = new();
    }

    public class MonthlyReportViewModel
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public string MonthName { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int TotalRequests { get; set; }
        public int CompletedRequests { get; set; }
        public int PendingRequests { get; set; }
        public int InProgressRequests { get; set; }
        public int CancelledRequests { get; set; }
        public List<DailyRequestCount> DailyDistribution { get; set; } = new();
    }

    public class YearlyReportViewModel
    {
        public int Year { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int TotalRequests { get; set; }
        public int CompletedRequests { get; set; }
        public int PendingRequests { get; set; }
        public int InProgressRequests { get; set; }
        public int CancelledRequests { get; set; }
        public List<MonthlyRequestCount> MonthlyDistribution { get; set; } = new();
    }

    public class MonthlyTrend
    {
        public string Month { get; set; } = string.Empty;
        public int RequestCount { get; set; }
    }

    public class UserPerformance
    {
        public string UserName { get; set; } = string.Empty;
        public int CompletedRequests { get; set; }
        public double AverageCompletionDays { get; set; }
    }

    public class DailyRequestCount
    {
        public DateTime Date { get; set; }
        public int Count { get; set; }
    }

    public class MonthlyRequestCount
    {
        public int Month { get; set; }
        public string MonthName { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    #endregion
}
