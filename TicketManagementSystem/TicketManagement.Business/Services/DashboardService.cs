using Microsoft.Extensions.Logging;
using TicketManagement.Data.UnitOfWork;
using TicketManagement.Models.Entities;

namespace TicketManagement.Business.Services
{
    /// <summary>
    /// Dashboard istatistikleri ve raporlama servisi implementation'ı
    /// Ana sayfa ve raporlar için gerekli verileri sağlar
    /// </summary>
    public class DashboardService : IDashboardService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ILogger<DashboardService> _logger;

        public DashboardService(IUnitOfWork unitOfWork, ILogger<DashboardService> logger)
        {
            _unitOfWork = unitOfWork;
            _logger = logger;
        }

        /// <summary>
        /// Dashboard ana istatistiklerini getirir
        /// </summary>
        public async Task<DashboardStats> GetDashboardStatsAsync(string userId, string userRole)
        {
            try
            {
                var now = DateTime.Now;
                var today = now.Date;
                var weekStart = today.AddDays(-(int)today.DayOfWeek);
                var monthStart = new DateTime(now.Year, now.Month, 1);

                // Rol bazlı request filtresi
                var requestsQuery = _unitOfWork.RequestRepository.GetWhere(r => true);
                
                if (userRole == "Standard")
                {
                    // Standard user sadece kendi taleplerinşi görebilir
                    requestsQuery = requestsQuery.Where(r => r.CreatedById == userId || r.AssignedToId == userId);
                }

                var requests = requestsQuery.ToList();

                // Temel istatistikler
                var totalRequests = requests.Count;
                var pendingRequests = requests.Count(r => r.Status == "Bekliyor");
                var inProgressRequests = requests.Count(r => r.Status == "IslemeAlindi");
                var completedRequests = requests.Count(r => r.Status == "Bitti");
                
                // Geciken talepler (ExpirationDate geçmiş ve tamamlanmamış)
                var overdueRequests = requests.Count(r => 
                    r.ExpirationDate.HasValue && 
                    r.ExpirationDate < now && 
                    r.Status != "Bitti" && 
                    r.Status != "Iptal");
                
                // Zaman aşımına uğrayan talepler (EstimatedDuration geçmiş)
                var timedOutRequests = requests.Count(r => 
                    r.EstimatedDuration.HasValue && 
                    r.CreateDate.AddHours(r.EstimatedDuration.Value) < now && 
                    r.Status != "Bitti" && 
                    r.Status != "Iptal");

                // Zaman bazlı istatistikler
                var todayRequests = requests.Count(r => r.CreateDate >= today);
                var weekRequests = requests.Count(r => r.CreateDate >= weekStart);
                var monthRequests = requests.Count(r => r.CreateDate >= monthStart);

                // Tamamlanma süreleri (gün cinsinden)
                var completedWithDates = requests
                    .Where(r => r.Status == "Bitti" && r.CompletionDate.HasValue)
                    .ToList();
                
                var averageCompletionTime = completedWithDates.Any() 
                    ? completedWithDates.Average(r => (r.CompletionDate!.Value - r.CreateDate).TotalDays)
                    : 0;

                var completionRate = totalRequests > 0 
                    ? (double)completedRequests / totalRequests * 100 
                    : 0;

                // Kullanıcı istatistikleri
                var users = _unitOfWork.UserRepository.GetAll();
                var totalUsers = users.Count();
                var activeUsers = users.Count(u => u.IsActive);

                // Not istatistikleri
                var totalNotes = _unitOfWork.RequestNoteRepository
                    .GetWhere(n => n.IsActive)
                    .Count();

                return new DashboardStats
                {
                    TotalRequests = totalRequests,
                    PendingRequests = pendingRequests,
                    InProgressRequests = inProgressRequests,
                    CompletedRequests = completedRequests,
                    OverdueRequests = overdueRequests,
                    TimedOutRequests = timedOutRequests,
                    TodayRequests = todayRequests,
                    WeekRequests = weekRequests,
                    MonthRequests = monthRequests,
                    AverageCompletionTime = Math.Round(averageCompletionTime, 1),
                    CompletionRate = Math.Round(completionRate, 1),
                    TotalUsers = totalUsers,
                    ActiveUsers = activeUsers,
                    TotalNotes = totalNotes
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting dashboard stats for user {UserId}", userId);
                return new DashboardStats();
            }
        }

        /// <summary>
        /// Son X gündeki talep dağılım grafiği verisini getirir
        /// </summary>
        public async Task<DashboardChartData> GetRequestTrendDataAsync(int days = 30)
        {
            try
            {
                var startDate = DateTime.Now.Date.AddDays(-days);
                var requests = _unitOfWork.RequestRepository
                    .GetWhere(r => r.CreateDate >= startDate)
                    .ToList();

                var dailyData = new List<int>();
                var labels = new List<string>();

                for (int i = days - 1; i >= 0; i--)
                {
                    var date = DateTime.Now.Date.AddDays(-i);
                    var dayRequests = requests.Count(r => r.CreateDate.Date == date);
                    
                    dailyData.Add(dayRequests);
                    labels.Add(date.ToString("dd MMM"));
                }

                return new DashboardChartData
                {
                    Labels = labels,
                    Data = dailyData,
                    Title = $"Son {days} Günlük Talep Trendi",
                    Type = "line",
                    BackgroundColors = new List<string> { "rgba(54, 162, 235, 0.2)" },
                    BorderColors = new List<string> { "rgba(54, 162, 235, 1)" }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting request trend data");
                return new DashboardChartData();
            }
        }

        /// <summary>
        /// Statü dağılımı pasta grafik verisini getirir
        /// </summary>
        public async Task<DashboardChartData> GetStatusDistributionAsync()
        {
            try
            {
                var requests = _unitOfWork.RequestRepository.GetAll().ToList();
                var statusGroups = requests
                    .GroupBy(r => r.Status)
                    .Select(g => new { Status = g.Key, Count = g.Count() })
                    .OrderBy(x => x.Status)
                    .ToList();

                var data = statusGroups.Select(x => x.Count).ToList();
                var labels = statusGroups.Select(x => GetStatusDisplayName(x.Status)).ToList();

                // Debug için log ekle
                _logger.LogInformation("Status Distribution: Labels={Labels}, Data={Data}", 
                    string.Join(",", labels), string.Join(",", data));

                return new DashboardChartData
                {
                    Labels = labels,
                    Data = data,
                    Title = "Talep Durumu Dağılımı",
                    Type = "doughnut",
                    BackgroundColors = new List<string>
                    {
                        "rgba(255, 205, 86, 0.8)",  // Bekliyor - Sarı
                        "rgba(54, 162, 235, 0.8)",  // Onaylandı - Mavi
                        "rgba(255, 159, 64, 0.8)",  // İşleme Alındı - Turuncu
                        "rgba(75, 192, 192, 0.8)",  // Bitti - Yeşil
                        "rgba(255, 99, 132, 0.8)"   // İptal - Kırmızı
                    },
                    BorderColors = new List<string>
                    {
                        "rgba(255, 205, 86, 1)",
                        "rgba(54, 162, 235, 1)",
                        "rgba(255, 159, 64, 1)",
                        "rgba(75, 192, 192, 1)",
                        "rgba(255, 99, 132, 1)"
                    }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting status distribution data");
                return new DashboardChartData();
            }
        }

        /// <summary>
        /// Öncelik dağılımı grafik verisini getirir
        /// </summary>
        public async Task<DashboardChartData> GetPriorityDistributionAsync()
        {
            try
            {
                var requests = _unitOfWork.RequestRepository.GetAll().ToList();
                var priorityGroups = requests
                    .GroupBy(r => r.Priority)
                    .Select(g => new { Priority = g.Key, Count = g.Count() })
                    .OrderBy(x => x.Priority)
                    .ToList();

                var data = priorityGroups.Select(x => x.Count).ToList();
                var labels = priorityGroups.Select(x => GetPriorityDisplayName(x.Priority)).ToList();

                return new DashboardChartData
                {
                    Labels = labels,
                    Data = data,
                    Title = "Öncelik Dağılımı",
                    Type = "bar",
                    BackgroundColors = new List<string>
                    {
                        "rgba(201, 203, 207, 0.8)", // Düşük - Gri
                        "rgba(54, 162, 235, 0.8)",  // Normal - Mavi
                        "rgba(255, 159, 64, 0.8)",  // Yüksek - Turuncu
                        "rgba(255, 99, 132, 0.8)"   // Acil - Kırmızı
                    }
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting priority distribution data");
                return new DashboardChartData();
            }
        }

        /// <summary>
        /// En aktif kullanıcıları getirir
        /// </summary>
        public async Task<List<UserActivity>> GetTopUsersAsync(int count = 5)
        {
            try
            {
                var requests = _unitOfWork.RequestRepository.GetAll().ToList();
                var notes = _unitOfWork.RequestNoteRepository.GetWhere(n => n.IsActive).ToList();
                var users = _unitOfWork.UserRepository.GetAll().ToList();

                var userActivities = users.Select(user =>
                {
                    var userRequests = requests.Where(r => r.CreatedById == user.Id).Count();
                    var assignedRequests = requests.Where(r => r.AssignedToId == user.Id).Count();
                    var userNotes = notes.Where(n => n.AddedById == user.Id).Count();
                    var lastActivity = requests
                        .Where(r => r.CreatedById == user.Id)
                        .OrderByDescending(r => r.CreateDate)
                        .FirstOrDefault()?.CreateDate;

                    return new UserActivity
                    {
                        UserId = user.Id,
                        UserName = user.UserName ?? "",
                        FullName = user.FullName,
                        RequestsCreated = userRequests,
                        RequestsAssigned = assignedRequests,
                        NotesAdded = userNotes,
                        LastActivity = lastActivity,
                        Role = user.UserRole
                    };
                })
                .OrderByDescending(ua => ua.RequestsCreated + ua.NotesAdded)
                .Take(count)
                .ToList();

                return userActivities;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting top users");
                return new List<UserActivity>();
            }
        }

        /// <summary>
        /// Geciken talepleri getirir - Pagination desteği ile
        /// </summary>
        public async Task<List<Request>> GetOverdueRequestsAsync(int count = 0, int skip = 0)
        {
            try
            {
                var now = DateTime.Now;
                IQueryable<Request> query = _unitOfWork.RequestRepository
                    .GetWhere(r => 
                        r.ExpirationDate.HasValue && 
                        r.ExpirationDate < now && 
                        r.Status != "Bitti" && 
                        r.Status != "Iptal")
                    .OrderBy(r => r.ExpirationDate);

                if (count > 0)
                {
                    query = query.Skip(skip).Take(count);
                }

                var overdueRequests = query.ToList();
                return overdueRequests;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting overdue requests");
                return new List<Request>();
            }
        }

        /// <summary>
        /// Zaman aşımına uğrayan talepleri getirir - Pagination desteği ile
        /// </summary>
        public async Task<List<Request>> GetTimedOutRequestsAsync(int count = 0, int skip = 0)
        {
            try
            {
                var now = DateTime.Now;
                var allTimedOut = _unitOfWork.RequestRepository
                    .GetWhere(r => 
                        r.EstimatedDuration.HasValue && 
                        r.Status != "Bitti" && 
                        r.Status != "Iptal")
                    .ToList()
                    .Where(r => r.CreateDate.AddHours(r.EstimatedDuration!.Value) < now)
                    .OrderBy(r => r.CreateDate);

                var timedOutRequests = count > 0 
                    ? allTimedOut.Skip(skip).Take(count).ToList()
                    : allTimedOut.ToList();

                return timedOutRequests;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting timed out requests");
                return new List<Request>();
            }
        }

        /// <summary>
        /// Son eklenen talepleri getirir - Pagination desteği ile
        /// </summary>
        public async Task<List<Request>> GetRecentRequestsAsync(int count = 10, int skip = 0)
        {
            try
            {
                var recentRequests = _unitOfWork.RequestRepository
                    .GetAll()
                    .OrderByDescending(r => r.CreateDate)
                    .Skip(skip)
                    .Take(count)
                    .ToList();

                return recentRequests;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting recent requests");
                return new List<Request>();
            }
        }

        /// <summary>
        /// Son eklenen notları getirir
        /// </summary>
        public async Task<List<RequestNote>> GetRecentNotesAsync(int count = 10)
        {
            try
            {
                var recentNotes = _unitOfWork.RequestNoteRepository
                    .GetWhere(n => n.IsActive)
                    .OrderByDescending(n => n.CreatedAt)
                    .Take(count)
                    .ToList();

                return recentNotes;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting recent notes");
                return new List<RequestNote>();
            }
        }

        /// <summary>
        /// Aylık performans raporunu getirir
        /// </summary>
        public async Task<MonthlyPerformance> GetMonthlyPerformanceAsync(int month, int year)
        {
            try
            {
                _logger.LogInformation("📊 Getting monthly performance for {Year}-{Month:00}", year, month);
                
                var startDate = new DateTime(year, month, 1);
                var endDate = startDate.AddMonths(1).AddDays(-1).AddHours(23).AddMinutes(59).AddSeconds(59); // Ayın son gününün sonuna kadar

                _logger.LogInformation("📅 Date range: {StartDate} to {EndDate}", startDate, endDate);

                var requests = _unitOfWork.RequestRepository
                    .GetWhere(r => r.CreateDate >= startDate && r.CreateDate <= endDate)
                    .ToList();

                _logger.LogInformation("📋 Found {Count} requests for the period", requests.Count);

                var created = requests.Count;
                var completed = requests.Count(r => r.Status == "Bitti");
                
                // Overdue hesaplama - Sadece aktif talepler (İptal edilmemiş ve bitmemiş)
                var calculationDate = DateTime.Now.Date;
                var overdue = requests.Count(r => 
                    r.ExpirationDate.HasValue && 
                    r.ExpirationDate.Value.Date < calculationDate && 
                    r.Status != "Bitti" && 
                    r.Status != "Iptal");

                var completedWithDates = requests
                    .Where(r => r.Status == "Bitti" && r.CompletionDate.HasValue)
                    .ToList();

                var avgResolutionTime = completedWithDates.Any()
                    ? completedWithDates.Average(r => (r.CompletionDate!.Value - r.CreateDate).TotalDays)
                    : 0;

                var completionRate = created > 0 ? (double)completed / created * 100 : 0;

                // Günlük veriler
                var dailyStats = new List<DailyStats>();
                for (var date = startDate; date <= endDate; date = date.AddDays(1))
                {
                    var dayRequests = requests.Where(r => r.CreateDate.Date == date.Date).ToList();
                    var dayCreated = dayRequests.Count;
                    var dayCompleted = dayRequests.Count(r => r.Status == "Bitti");
                    var dayInProgress = dayRequests.Count(r => r.Status == "IslemeAlindi");
                    var dayPending = dayRequests.Count(r => r.Status == "Bekliyor");
                    var dayApproved = dayRequests.Count(r => r.Status == "Onaylandi");
                    var dayCancelled = dayRequests.Count(r => r.Status == "Iptal");
                    
                    dailyStats.Add(new DailyStats
                    {
                        Date = date,
                        Created = dayCreated,          // O gün yaratılan toplam talep
                        Completed = dayCompleted,      // O gün yaratılan taleplerden tamamlananlar
                        InProgress = dayInProgress,    // O gün yaratılan taleplerden işlemde olanlar
                        Pending = dayPending,          // O gün yaratılan taleplerden bekleyenler
                        Approved = dayApproved,        // O gün yaratılan taleplerden onaylananlar
                        Cancelled = dayCancelled       // O gün yaratılan taleplerden iptal edilenler
                    });
                }

                var result = new MonthlyPerformance
                {
                    Month = month,
                    Year = year,
                    RequestsCreated = created,
                    RequestsCompleted = completed,
                    RequestsOverdue = overdue,
                    AverageResolutionTime = Math.Round(avgResolutionTime, 1),
                    CompletionRate = Math.Round(completionRate, 1),
                    DailyStats = dailyStats
                };

                _logger.LogInformation("📊 Monthly Performance Result: Created={Created}, Completed={Completed}, DailyStats={DailyCount}", 
                    created, completed, dailyStats.Count);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting monthly performance for {Month}/{Year}", month, year);
                return new MonthlyPerformance { Month = month, Year = year };
            }
        }

        /// <summary>
        /// Yıllık özet raporunu getirir
        /// </summary>
        public async Task<YearlySummary> GetYearlySummaryAsync(int year)
        {
            try
            {
                var startDate = new DateTime(year, 1, 1);
                var endDate = new DateTime(year, 12, 31, 23, 59, 59); // Günün sonuna kadar

                var requests = _unitOfWork.RequestRepository
                    .GetWhere(r => r.CreateDate >= startDate && r.CreateDate <= endDate)
                    .ToList();

                var total = requests.Count;
                var completed = requests.Count(r => r.Status == "Bitti");
                var completionRate = total > 0 ? (double)completed / total * 100 : 0;

                var completedWithDates = requests
                    .Where(r => r.Status == "Bitti" && r.CompletionDate.HasValue)
                    .ToList();

                var avgResolutionTime = completedWithDates.Any()
                    ? completedWithDates.Average(r => (r.CompletionDate!.Value - r.CreateDate).TotalDays)
                    : 0;

                // Aylık istatistikler
                var monthlyStats = new List<MonthlyStats>();
                var monthNames = new[] { "", "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran",
                                        "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık" };

                // Overdue hesaplaması için sabit bir referans tarihi kullan
                var calculationDate = DateTime.Now.Date;

                for (int month = 1; month <= 12; month++)
                {
                    var monthRequests = requests.Where(r => r.CreateDate.Month == month).ToList();
                    var monthCreated = monthRequests.Count;
                    var monthCompleted = monthRequests.Count(r => r.Status == "Bitti");
                    var monthPending = monthRequests.Count(r => r.Status == "Bekliyor");
                    var monthInProgress = monthRequests.Count(r => r.Status == "IslemeAlindi");
                    var monthApproved = monthRequests.Count(r => r.Status == "Onaylandi");
                    var monthCancelled = monthRequests.Count(r => r.Status == "Iptal");
                    
                    // Overdue hesaplama - Sadece aktif talepler (İptal edilmemiş ve bitmemiş)
                    var monthOverdue = monthRequests.Count(r => 
                        r.ExpirationDate.HasValue && 
                        r.ExpirationDate.Value.Date < calculationDate && 
                        r.Status != "Bitti" && 
                        r.Status != "Iptal");
                    
                    var monthCompletionRate = monthCreated > 0 ? (double)monthCompleted / monthCreated * 100 : 0;

                    monthlyStats.Add(new MonthlyStats
                    {
                        Month = month,
                        MonthName = monthNames[month],
                        Created = monthCreated,        // O ay YARATILAN toplam talep sayısı
                        Completed = monthCompleted,    // O ay yaratılan taleplerden tamamlananlar
                        Pending = monthPending,        // O ay yaratılan taleplerden bekleyenler
                        InProgress = monthInProgress,  // O ay yaratılan taleplerden işlemde olanlar
                        Approved = monthApproved,      // O ay yaratılan taleplerden onaylananlar
                        Cancelled = monthCancelled,    // O ay yaratılan taleplerden iptal edilenler
                        Overdue = monthOverdue,        // O ay yaratılan taleplerden vadesi geçenler
                        CompletionRate = Math.Round(monthCompletionRate, 1)
                    });
                }

                // En iyi/kötü performans gösteren ayı hesapla - Sadece talep olan ayları dikkate al
                var monthsWithRequests = monthlyStats.Where(m => m.Created > 0).ToList();
                
                var topMonth = monthsWithRequests.Any() 
                    ? monthsWithRequests.OrderByDescending(m => m.CompletionRate).ThenByDescending(m => m.Completed).First()
                    : null;
                
                var worstMonth = monthsWithRequests.Any() 
                    ? monthsWithRequests.OrderBy(m => m.CompletionRate).ThenBy(m => m.Completed).First()
                    : null;

                return new YearlySummary
                {
                    Year = year,
                    TotalRequests = total,
                    CompletedRequests = completed,
                    CompletionRate = Math.Round(completionRate, 1),
                    AverageResolutionTime = Math.Round(avgResolutionTime, 1),
                    MonthlyStats = monthlyStats,
                    TopPerformingMonth = topMonth?.MonthName ?? "",
                    WorstPerformingMonth = worstMonth?.MonthName ?? ""
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting yearly summary for {Year}", year);
                return new YearlySummary { Year = year };
            }
        }

        /// <summary>
        /// Son taleplerin toplam sayısını getirir
        /// </summary>
        public async Task<int> GetRecentRequestsCountAsync()
        {
            try
            {
                return _unitOfWork.RequestRepository.GetAll().Count();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting recent requests count");
                return 0;
            }
        }

        /// <summary>
        /// Geciken taleplerin toplam sayısını getirir
        /// </summary>
        public async Task<int> GetOverdueRequestsCountAsync()
        {
            try
            {
                var now = DateTime.Now;
                return _unitOfWork.RequestRepository
                    .GetWhere(r => 
                        r.ExpirationDate.HasValue && 
                        r.ExpirationDate < now && 
                        r.Status != "Bitti" && 
                        r.Status != "Iptal")
                    .Count();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting overdue requests count");
                return 0;
            }
        }

        /// <summary>
        /// Zaman aşımına uğrayan taleplerin toplam sayısını getirir
        /// </summary>
        public async Task<int> GetTimedOutRequestsCountAsync()
        {
            try
            {
                var now = DateTime.Now;
                var timedOutCount = _unitOfWork.RequestRepository
                    .GetWhere(r => 
                        r.EstimatedDuration.HasValue && 
                        r.Status != "Bitti" && 
                        r.Status != "Iptal")
                    .ToList()
                    .Count(r => r.CreateDate.AddHours(r.EstimatedDuration!.Value) < now);

                return timedOutCount;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting timed out requests count");
                return 0;
            }
        }

        #region Helper Methods

        /// <summary>
        /// Statü display name getirir
        /// </summary>
        private string GetStatusDisplayName(string status)
        {
            return status switch
            {
                "Bekliyor" => "Bekliyor",
                "Onaylandi" => "Onaylandı",
                "IslemeAlindi" => "İşleme Alındı",
                "Bitti" => "Tamamlandı",
                "Iptal" => "İptal Edildi",
                _ => status
            };
        }

        /// <summary>
        /// Öncelik display name getirir
        /// </summary>
        private string GetPriorityDisplayName(int priority)
        {
            return priority switch
            {
                1 => "Düşük",
                2 => "Normal",
                3 => "Yüksek", 
                4 => "Kritik",
                _ => "Normal"
            };
        }

        #endregion
    }
}
