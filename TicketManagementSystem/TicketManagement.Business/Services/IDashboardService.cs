using TicketManagement.Models.Entities;

namespace TicketManagement.Business.Services
{
    /// <summary>
    /// Dashboard istatistikleri ve raporlama servisi interface'i
    /// Ana sayfa ve raporlar için gerekli verileri sağlar
    /// </summary>
    public interface IDashboardService
    {
        /// <summary>
        /// Dashboard ana istatistiklerini getirir
        /// </summary>
        /// <param name="userId">Kullanıcı ID'si (rol bazlı filtreleme için)</param>
        /// <param name="userRole">Kullanıcı rolü</param>
        /// <returns>Dashboard istatistikleri</returns>
        Task<DashboardStats> GetDashboardStatsAsync(string userId, string userRole);

        /// <summary>
        /// Son X gündeki talep dağılım grafiği verisini getirir
        /// </summary>
        /// <param name="days">Kaç günlük veri (varsayılan 30)</param>
        /// <returns>Günlük talep sayıları</returns>
        Task<DashboardChartData> GetRequestTrendDataAsync(int days = 30);

        /// <summary>
        /// Statü dağılımı pasta grafik verisini getirir
        /// </summary>
        /// <returns>Statü bazlı talep sayıları</returns>
        Task<DashboardChartData> GetStatusDistributionAsync();

        /// <summary>
        /// Öncelik dağılımı grafik verisini getirir
        /// </summary>
        /// <returns>Öncelik bazlı talep sayıları</returns>
        Task<DashboardChartData> GetPriorityDistributionAsync();

        /// <summary>
        /// En aktif kullanıcıları getirir (en çok talep oluşturan)
        /// </summary>
        /// <param name="count">Kaç kullanıcı getirilecek (varsayılan 5)</param>
        /// <returns>Kullanıcı istatistikleri</returns>
        Task<List<UserActivity>> GetTopUsersAsync(int count = 5);

        /// <summary>
        /// Geciken talepleri getirir (süresi dolmuş) - Pagination desteği ile
        /// </summary>
        /// <param name="count">Kaç talep getirilecek (0=tümü)</param>
        /// <param name="skip">Kaç talepten sonra başlanacak</param>
        /// <returns>Geciken talep listesi</returns>
        Task<List<Request>> GetOverdueRequestsAsync(int count = 0, int skip = 0);

        /// <summary>
        /// Zaman aşımına uğrayan talepleri getirir - Pagination desteği ile
        /// </summary>
        /// <param name="count">Kaç talep getirilecek (0=tümü)</param>
        /// <param name="skip">Kaç talepten sonra başlanacak</param>
        /// <returns>Zaman aşımına uğrayan talep listesi</returns>
        Task<List<Request>> GetTimedOutRequestsAsync(int count = 0, int skip = 0);

        /// <summary>
        /// Son eklenen talepleri getirir - Pagination desteği ile
        /// </summary>
        /// <param name="count">Kaç talep getirilecek (varsayılan 10)</param>
        /// <param name="skip">Kaç talepten sonra başlanacak</param>
        /// <returns>Son talep listesi</returns>
        Task<List<Request>> GetRecentRequestsAsync(int count = 10, int skip = 0);

        /// <summary>
        /// Son eklenen notları getirir
        /// </summary>
        /// <param name="count">Kaç not getirilecek (varsayılan 10)</param>
        /// <returns>Son not listesi</returns>
        Task<List<RequestNote>> GetRecentNotesAsync(int count = 10);

        /// <summary>
        /// Aylık performans raporunu getirir
        /// </summary>
        /// <param name="month">Ay (1-12)</param>
        /// <param name="year">Yıl</param>
        /// <returns>Aylık performans verileri</returns>
        Task<MonthlyPerformance> GetMonthlyPerformanceAsync(int month, int year);

        /// <summary>
        /// Yıllık özet raporunu getirir
        /// </summary>
        /// <param name="year">Yıl</param>
        /// <returns>Yıllık özet verileri</returns>
        Task<YearlySummary> GetYearlySummaryAsync(int year);

        /// <summary>
        /// Son taleplerin toplam sayısını getirir
        /// </summary>
        /// <returns>Toplam talep sayısı</returns>
        Task<int> GetRecentRequestsCountAsync();

        /// <summary>
        /// Geciken taleplerin toplam sayısını getirir
        /// </summary>
        /// <returns>Geciken talep sayısı</returns>
        Task<int> GetOverdueRequestsCountAsync();

        /// <summary>
        /// Zaman aşımına uğrayan taleplerin toplam sayısını getirir
        /// </summary>
        /// <returns>Zaman aşımına uğrayan talep sayısı</returns>
        Task<int> GetTimedOutRequestsCountAsync();
    }

    #region Data Models

    /// <summary>
    /// Dashboard ana istatistik modeli
    /// </summary>
    public class DashboardStats
    {
        public int TotalRequests { get; set; }
        public int PendingRequests { get; set; }
        public int InProgressRequests { get; set; }
        public int CompletedRequests { get; set; }
        public int OverdueRequests { get; set; }
        public int TimedOutRequests { get; set; }
        public int TodayRequests { get; set; }
        public int WeekRequests { get; set; }
        public int MonthRequests { get; set; }
        public double AverageCompletionTime { get; set; } // Gün cinsinden
        public double CompletionRate { get; set; } // Yüzde
        public int TotalUsers { get; set; }
        public int ActiveUsers { get; set; } // Son 30 gün içinde aktif
        public int TotalNotes { get; set; }
    }

    /// <summary>
    /// Grafik veri modeli
    /// </summary>
    public class DashboardChartData
    {
        public List<string> Labels { get; set; } = new();
        public List<int> Data { get; set; } = new();
        public List<string> BackgroundColors { get; set; } = new();
        public List<string> BorderColors { get; set; } = new();
        public string Title { get; set; } = string.Empty;
        public string Type { get; set; } = "line"; // line, bar, pie, doughnut
    }

    /// <summary>
    /// Kullanıcı aktivite modeli
    /// </summary>
    public class UserActivity
    {
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public int RequestsCreated { get; set; }
        public int RequestsAssigned { get; set; }
        public int NotesAdded { get; set; }
        public DateTime? LastActivity { get; set; }
        public string Role { get; set; } = string.Empty;
    }

    /// <summary>
    /// Aylık performans modeli
    /// </summary>
    public class MonthlyPerformance
    {
        public int Month { get; set; }
        public int Year { get; set; }
        public int RequestsCreated { get; set; }
        public int RequestsCompleted { get; set; }
        public int RequestsOverdue { get; set; }
        public double AverageResolutionTime { get; set; }
        public double CompletionRate { get; set; }
        public List<DailyStats> DailyStats { get; set; } = new();
    }

    /// <summary>
    /// Günlük istatistik modeli
    /// </summary>
    public class DailyStats
    {
        public DateTime Date { get; set; }
        public int Created { get; set; }        // O gün yaratılan toplam talep sayısı
        public int Completed { get; set; }      // O gün yaratılan taleplerden tamamlananlar
        public int InProgress { get; set; }     // O gün yaratılan taleplerden işlemde olanlar  
        public int Pending { get; set; }        // O gün yaratılan taleplerden bekleyenler
        public int Approved { get; set; }       // O gün yaratılan taleplerden onaylananlar
        public int Cancelled { get; set; }      // O gün yaratılan taleplerden iptal edilenler
    }

    /// <summary>
    /// Yıllık özet modeli
    /// </summary>
    public class YearlySummary
    {
        public int Year { get; set; }
        public int TotalRequests { get; set; }
        public int CompletedRequests { get; set; }
        public double CompletionRate { get; set; }
        public double AverageResolutionTime { get; set; }
        public List<MonthlyStats> MonthlyStats { get; set; } = new();
        public string TopPerformingMonth { get; set; } = string.Empty;
        public string WorstPerformingMonth { get; set; } = string.Empty;
    }

    /// <summary>
    /// Aylık istatistik modeli
    /// </summary>
    public class MonthlyStats
    {
        public int Month { get; set; }
        public string MonthName { get; set; } = string.Empty;
        public int Created { get; set; }
        public int Completed { get; set; }
        public int Pending { get; set; }        // Bekleyen
        public int InProgress { get; set; }     // İşlemde
        public int Approved { get; set; }       // Onaylanan
        public int Cancelled { get; set; }      // İptal
        public int Overdue { get; set; }        // Vadesi geçen
        public double CompletionRate { get; set; }
    }

    #endregion
}
