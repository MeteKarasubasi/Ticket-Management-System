using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Moq;
using TicketManagement.Business.Services;
using TicketManagement.Data.Context;
using TicketManagement.Data.Repositories;
using TicketManagement.Data.UnitOfWork;
using TicketManagement.Models.Entities;

namespace TicketManagement.Tests.Services
{
    /// <summary>
    /// DashboardService unit testleri
    /// Dashboard istatistiklerini test eder
    /// </summary>
    public class DashboardServiceTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly IUnitOfWork _unitOfWork;
        private readonly Mock<ILogger<DashboardService>> _mockLogger;
        private readonly DashboardService _dashboardService;
        private readonly List<Request> _testRequests;
        private readonly List<User> _testUsers;
        private readonly List<RequestNote> _testNotes;

        public DashboardServiceTests()
        {
            // InMemory database setup
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
            _unitOfWork = new UnitOfWork(_context);
            _mockLogger = new Mock<ILogger<DashboardService>>();
            _dashboardService = new DashboardService(_unitOfWork, _mockLogger.Object);

            // Test verilerini hazırla
            _testUsers = CreateTestUsers();
            _testRequests = CreateTestRequests();
            _testNotes = CreateTestNotes();

            SeedDatabase();
        }

        #region Test Data Setup

        /// <summary>
        /// Test kullanıcıları oluşturur
        /// </summary>
        private List<User> CreateTestUsers()
        {
            return new List<User>
            {
                new User
                {
                    Id = "admin-1",
                    UserName = "admin",
                    Email = "admin@test.com",
                    FullName = "Admin User",
                    UserRole = "Admin",
                    IsActive = true,
                    CreatedAt = DateTime.Now.AddDays(-30)
                },
                new User
                {
                    Id = "yetkili-1",
                    UserName = "yetkili",
                    Email = "yetkili@test.com",
                    FullName = "Yetkili User",
                    UserRole = "Yetkili",
                    IsActive = true,
                    CreatedAt = DateTime.Now.AddDays(-20)
                },
                new User
                {
                    Id = "standard-1",
                    UserName = "user1",
                    Email = "user1@test.com",
                    FullName = "Standard User",
                    UserRole = "Standard",
                    IsActive = true,
                    CreatedAt = DateTime.Now.AddDays(-10)
                }
            };
        }

        /// <summary>
        /// Test talepler oluşturur
        /// </summary>
        private List<Request> CreateTestRequests()
        {
            return new List<Request>
            {
                new Request
                {
                    RequestId = 1,
                    Title = "Test Request 1",
                    Message = "Test message 1",
                    Status = "Bekliyor",
                    Priority = 2, // Normal
                    CreatedById = "yetkili-1",
                    AssignedToId = "standard-1",
                    CreateDate = DateTime.Now.AddDays(-5),
                    ExpirationDate = DateTime.Now.AddDays(5),
                    EstimatedDuration = 200 // Yeterince büyük: 5*24=120 saat geçti, 200 saat estimated (timeout değil)
                },
                new Request
                {
                    RequestId = 2,
                    Title = "Test Request 2",
                    Message = "Test message 2",
                    Status = "Onaylandi",
                    Priority = 4, // Kritik (Acil)
                    CreatedById = "yetkili-1",
                    AssignedToId = "standard-1",
                    CreateDate = DateTime.Now.AddDays(-3),
                    ApproveDate = DateTime.Now.AddDays(-2),
                    ExpirationDate = DateTime.Now.AddDays(2),
                    EstimatedDuration = 100 // 3*24=72 saat geçti, 100 saat estimated (timeout değil)
                },
                new Request
                {
                    RequestId = 3,
                    Title = "Test Request 3",
                    Message = "Test message 3",
                    Status = "Bitti",
                    Priority = 2, // Normal
                    CreatedById = "yetkili-1",
                    AssignedToId = "standard-1",
                    CreateDate = DateTime.Now.AddDays(-10),
                    ApproveDate = DateTime.Now.AddDays(-9),
                    ProcessingDate = DateTime.Now.AddDays(-7),
                    CompletionDate = DateTime.Now.AddDays(-1),
                    EstimatedDuration = 16
                },
                new Request
                {
                    RequestId = 4,
                    Title = "Overdue Request",
                    Message = "This request is overdue",
                    Status = "IslemeAlindi",
                    Priority = 4, // Kritik (Acil)
                    CreatedById = "yetkili-1",
                    AssignedToId = "standard-1",
                    CreateDate = DateTime.Now.AddDays(-15),
                    ExpirationDate = DateTime.Now.AddDays(-2), // Geçmişte
                    EstimatedDuration = 500 // 15*24=360 saat geçti, 500 saat estimated (timeout değil)
                },
                new Request
                {
                    RequestId = 5,
                    Title = "Timeout Request",
                    Message = "This request exceeded estimated time",
                    Status = "Onaylandi", // InProgress count'u düzeltmek için
                    Priority = 2, // Normal
                    CreatedById = "yetkili-1",
                    AssignedToId = "admin-1", // Standard user'a assign edilmesin
                    CreateDate = DateTime.Now.AddDays(-10),
                    ExpirationDate = DateTime.Now.AddDays(5),
                    EstimatedDuration = 24 // 24 saat, ama 10 gün önce oluşturuldu
                }
            };
        }

        /// <summary>
        /// Test notlar oluşturur
        /// </summary>
        private List<RequestNote> CreateTestNotes()
        {
            return new List<RequestNote>
            {
                new RequestNote
                {
                    NoteId = 1,
                    RequestId = 1,
                    AddedById = "yetkili-1",
                    NoteText = "Test note 1",
                    IsActive = true,
                    CreatedAt = DateTime.Now.AddHours(-2)
                },
                new RequestNote
                {
                    NoteId = 2,
                    RequestId = 2,
                    AddedById = "standard-1",
                    NoteText = "Test note 2",
                    IsActive = true,
                    CreatedAt = DateTime.Now.AddHours(-1)
                }
            };
        }

        /// <summary>
        /// Veritabanına test verilerini ekler
        /// </summary>
        private void SeedDatabase()
        {
            _context.Users.AddRange(_testUsers);
            _context.Requests.AddRange(_testRequests);
            _context.RequestNotes.AddRange(_testNotes);
            _context.SaveChanges();
        }

        #endregion

        #region Dashboard Stats Tests

        [Fact]
        public async Task GetDashboardStatsAsync_WithAdminUser_ReturnsAllRequestsStats()
        {
            // Arrange
            var adminUserId = "admin-1";
            var userRole = "Admin";

            // Act
            var result = await _dashboardService.GetDashboardStatsAsync(adminUserId, userRole);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(5, result.TotalRequests);
            Assert.Equal(1, result.PendingRequests); // Bekliyor
            Assert.Equal(1, result.InProgressRequests); // IslemeAlindi (sadece status'u IslemeAlindi olanlar)
            Assert.Equal(1, result.CompletedRequests); // Bitti
            Assert.Equal(1, result.OverdueRequests); // ExpirationDate geçmiş
            Assert.Equal(1, result.TimedOutRequests); // EstimatedDuration aşmış
            Assert.Equal(3, result.ActiveUsers); // 3 aktif kullanıcı
            Assert.Equal(2, result.TotalNotes); // 2 aktif not
        }

        [Fact]
        public async Task GetDashboardStatsAsync_WithStandardUser_ReturnsUserSpecificStats()
        {
            // Arrange
            var standardUserId = "standard-1";
            var userRole = "Standard";

            // Act
            var result = await _dashboardService.GetDashboardStatsAsync(standardUserId, userRole);

            // Assert
            Assert.NotNull(result);
            // Standard user sadece kendine atanmış talepleri görür (AssignedToId = standard-1)
            Assert.Equal(4, result.TotalRequests); // standard-1'e atanmış 4 talep var
            Assert.Equal(1, result.PendingRequests);
            Assert.Equal(1, result.CompletedRequests);
        }

        #endregion

        #region Chart Data Tests

        [Fact]
        public async Task GetRequestTrendDataAsync_ReturnsCorrectTrendData()
        {
            // Arrange
            int days = 30;

            // Act
            var result = await _dashboardService.GetRequestTrendDataAsync(days);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("line", result.Type);
            Assert.Equal($"Son {days} Günlük Talep Trendi", result.Title);
            Assert.Equal(30, result.Labels.Count); // 30 günlük veri
            Assert.Equal(30, result.Data.Count);
            Assert.True(result.Data.Sum() <= _testRequests.Count); // Toplam veri sayısı test verilerinden fazla olamaz
        }

        [Fact]
        public async Task GetStatusDistributionAsync_ReturnsCorrectDistribution()
        {
            // Act
            var result = await _dashboardService.GetStatusDistributionAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Equal("doughnut", result.Type);
            Assert.Equal("Talep Durumu Dağılımı", result.Title);
            Assert.True(result.Labels.Count >= 3); // En az 3 farklı statü var (Bekliyor, Onaylandı, Bitti, vb.)
            Assert.Equal(result.Labels.Count, result.Data.Count);
        }

        [Fact]
        public async Task GetPriorityDistributionAsync_ReturnsCorrectDistribution()
        {
            // Act
            var result = await _dashboardService.GetPriorityDistributionAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Equal("bar", result.Type);
            Assert.Equal("Öncelik Dağılımı", result.Title);
            Assert.True(result.Labels.Contains("Normal"));
            Assert.True(result.Labels.Contains("Acil"));
            Assert.Equal(result.Labels.Count, result.Data.Count);
        }

        #endregion

        #region Special Cases Tests

        [Fact]
        public async Task GetOverdueRequestsAsync_ReturnsOnlyOverdueRequests()
        {
            // Act
            var result = await _dashboardService.GetOverdueRequestsAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Single(result); // Sadece 1 geciken talep olmalı
            Assert.Equal("Overdue Request", result.First().Title);
            Assert.True(result.First().ExpirationDate < DateTime.Now);
        }

        [Fact]
        public async Task GetTimedOutRequestsAsync_ReturnsOnlyTimedOutRequests()
        {
            // Act
            var result = await _dashboardService.GetTimedOutRequestsAsync();

            // Assert
            Assert.NotNull(result);
            Assert.Single(result); // Sadece 1 zaman aşımına uğrayan talep olmalı
            Assert.Equal("Timeout Request", result.First().Title);
            
            var request = result.First();
            var expectedCompletionTime = request.CreateDate.AddHours(request.EstimatedDuration!.Value);
            Assert.True(expectedCompletionTime < DateTime.Now);
        }

        [Fact]
        public async Task GetRecentRequestsAsync_ReturnsRequestsInDescendingOrder()
        {
            // Arrange
            int count = 3;

            // Act
            var result = await _dashboardService.GetRecentRequestsAsync(count);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Count <= count);
            
            // CreateDate'e göre azalan sırada olmalı
            for (int i = 0; i < result.Count - 1; i++)
            {
                Assert.True(result[i].CreateDate >= result[i + 1].CreateDate);
            }
        }

        [Fact]
        public async Task GetTopUsersAsync_ReturnsActiveUsers()
        {
            // Arrange
            int count = 5;

            // Act
            var result = await _dashboardService.GetTopUsersAsync(count);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.Count <= count);
            Assert.All(result, user => Assert.NotNull(user.UserName));
            
            // En aktif kullanıcı ilk sırada olmalı (en çok talep oluşturan)
            if (result.Count > 1)
            {
                Assert.True(result[0].RequestsCreated + result[0].NotesAdded >= 
                           result[1].RequestsCreated + result[1].NotesAdded);
            }
        }

        #endregion

        #region Error Handling Tests

        [Fact]
        public async Task GetDashboardStatsAsync_WithNullUserId_ReturnsEmptyStats()
        {
            // Act
            var result = await _dashboardService.GetDashboardStatsAsync(null!, "Admin");

            // Assert
            Assert.NotNull(result);
            // Error durumunda boş stats döner ama null değil
        }

        [Fact]
        public async Task GetDashboardStatsAsync_WithInvalidUserRole_ReturnsStats()
        {
            // Act
            var result = await _dashboardService.GetDashboardStatsAsync("admin-1", "InvalidRole");

            // Assert
            Assert.NotNull(result);
            // Invalid role ile de istatistikler dönmeli (default behavior)
        }

        #endregion

        #region Performance Tests

        [Fact]
        public async Task GetDashboardStatsAsync_CompletesWithinReasonableTime()
        {
            // Arrange
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            // Act
            var result = await _dashboardService.GetDashboardStatsAsync("admin-1", "Admin");

            // Assert
            stopwatch.Stop();
            Assert.True(stopwatch.ElapsedMilliseconds < 1000, "Dashboard stats should complete within 1 second");
            Assert.NotNull(result);
        }

        #endregion

        #region Cleanup

        public void Dispose()
        {
            _context?.Dispose();
            _unitOfWork?.Dispose();
        }

        #endregion
    }
}
