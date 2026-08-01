using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Moq;
using TicketManagement.Business.Services;
using TicketManagement.Data.Context;
using TicketManagement.Data.UnitOfWork;
using TicketManagement.Models.Entities;

namespace TicketManagement.Tests.Services
{
    /// <summary>
    /// RequestNoteService unit testleri
    /// Not ekleme, güncelleme, silme işlemlerini test eder
    /// </summary>
    public class RequestNoteServiceTests : IDisposable
    {
        private readonly ApplicationDbContext _context;
        private readonly IUnitOfWork _unitOfWork;
        private readonly Mock<ILogger<RequestNoteService>> _mockLogger;
        private readonly RequestNoteService _noteService;
        private readonly List<User> _testUsers;
        private readonly List<Request> _testRequests;

        public RequestNoteServiceTests()
        {
            // InMemory database setup
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
            _unitOfWork = new UnitOfWork(_context);
            _mockLogger = new Mock<ILogger<RequestNoteService>>();
            var mockNotificationService = new Mock<INotificationService>();
            _noteService = new RequestNoteService(_unitOfWork, mockNotificationService.Object, _mockLogger.Object);

            // Test verilerini hazırla
            _testUsers = CreateTestUsers();
            _testRequests = CreateTestRequests();

            SeedDatabase();
        }

        #region Test Data Setup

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
                    CreateDate = DateTime.Now.AddDays(-5)
                },
                new Request
                {
                    RequestId = 2,
                    Title = "Test Request 2",
                    Message = "Test message 2",
                    Status = "IslemeAlindi",
                    Priority = 4, // Kritik (Acil)
                    CreatedById = "admin-1",
                    AssignedToId = "yetkili-1",
                    CreateDate = DateTime.Now.AddDays(-3)
                }
            };
        }

        private void SeedDatabase()
        {
            _context.Users.AddRange(_testUsers);
            _context.Requests.AddRange(_testRequests);
            _context.SaveChanges();
        }

        #endregion

        #region Add Note Tests

        [Fact]
        public async Task AddNoteAsync_WithValidData_AddsNoteSuccessfully()
        {
            // Arrange
            var requestId = 1;
            var userId = "yetkili-1";
            var noteText = "Test note content";
            var noteType = "Bilgi";
            var isPrivate = false;

            // Act
            var result = await _noteService.AddNoteAsync(requestId, userId, noteText, noteType, isPrivate);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(requestId, result.RequestId);
            Assert.Equal(userId, result.AddedById);
            Assert.Equal(noteText, result.NoteText);
            Assert.Equal(noteType, result.NoteType);
            Assert.Equal(isPrivate, result.IsPrivate);
            Assert.True(result.IsActive);
            Assert.True(result.CreatedAt <= DateTime.Now);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task AddNoteAsync_WithInvalidNoteText_ThrowsArgumentException(string invalidNoteText)
        {
            // Arrange
            var requestId = 1;
            var userId = "yetkili-1";
            var noteType = "Bilgi";

            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
                _noteService.AddNoteAsync(requestId, userId, invalidNoteText, noteType, false));
            
            Assert.Contains("Note text cannot be null or empty", exception.Message);
        }

        [Fact]
        public async Task AddNoteAsync_WithInvalidRequestId_ThrowsArgumentException()
        {
            // Arrange
            var invalidRequestId = 999;
            var userId = "yetkili-1";
            var noteText = "Test note";

            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
                _noteService.AddNoteAsync(invalidRequestId, userId, noteText, "Bilgi", false));
            
            Assert.Contains("Request with ID 999 not found", exception.Message);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task AddNoteAsync_WithInvalidUserId_ThrowsArgumentException(string invalidUserId)
        {
            // Arrange
            var requestId = 1;
            var noteText = "Test note";

            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
                _noteService.AddNoteAsync(requestId, invalidUserId, noteText, "Bilgi", false));
            
            Assert.Contains("User ID cannot be null or empty", exception.Message);
        }

        [Fact]
        public async Task AddNoteAsync_WithVeryLongText_TruncatesText()
        {
            // Arrange
            var requestId = 1;
            var userId = "yetkili-1";
            var longText = new string('A', 2500); // 2500 karakter (limit 2000)

            // Act
            var result = await _noteService.AddNoteAsync(requestId, userId, longText, "Bilgi", false);

            // Assert
            Assert.NotNull(result);
            Assert.True(result.NoteText.Length <= 2000);
            Assert.EndsWith("...", result.NoteText);
        }

        #endregion

        #region Get Notes Tests

        [Fact]
        public async Task GetNotesForRequestAsync_WithValidRequestId_ReturnsNotes()
        {
            // Arrange
            var requestId = 1;
            var userId = "yetkili-1";
            
            // İlk önce birkaç not ekle
            await _noteService.AddNoteAsync(requestId, userId, "Public note", "Bilgi", false);
            await _noteService.AddNoteAsync(requestId, userId, "Private note", "Gizli", true);

            // Act
            var result = await _noteService.GetNotesForRequestAsync(requestId);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(2, result.Count());
            Assert.All(result, note => Assert.Equal(requestId, note.RequestId));
            Assert.All(result, note => Assert.True(note.IsActive));
        }

        [Fact]
        public async Task GetNotesForRequestAsync_WithInvalidRequestId_ReturnsEmptyList()
        {
            // Act
            var result = await _noteService.GetNotesForRequestAsync(999);

            // Assert
            Assert.NotNull(result);
            Assert.Empty(result);
        }

        [Fact]
        public async Task GetNoteByIdAsync_WithValidId_ReturnsNote()
        {
            // Arrange
            var addedNote = await _noteService.AddNoteAsync(1, "yetkili-1", "Test note", "Bilgi", false);

            // Act
            var result = await _noteService.GetNoteByIdAsync(addedNote.NoteId);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(addedNote.NoteId, result.NoteId);
            Assert.Equal(addedNote.NoteText, result.NoteText);
        }

        [Fact]
        public async Task GetNoteByIdAsync_WithInvalidId_ReturnsNull()
        {
            // Act
            var result = await _noteService.GetNoteByIdAsync(999);

            // Assert
            Assert.Null(result);
        }

        #endregion

        #region Update Note Tests

        [Fact]
        public async Task UpdateNoteAsync_WithValidData_UpdatesNoteSuccessfully()
        {
            // Arrange
            var addedNote = await _noteService.AddNoteAsync(1, "yetkili-1", "Original text", "Bilgi", false);
            var newText = "Updated text";

            // Act
            var result = await _noteService.UpdateNoteAsync(addedNote.NoteId, newText);

            // Assert
            Assert.True(result);

            var updatedNote = await _noteService.GetNoteByIdAsync(addedNote.NoteId);
            Assert.NotNull(updatedNote);
            Assert.Equal(newText, updatedNote.NoteText);
            Assert.NotNull(updatedNote.UpdatedAt);
            Assert.True(updatedNote.UpdatedAt > addedNote.CreatedAt);
        }

        [Fact]
        public async Task UpdateNoteAsync_WithInvalidNoteId_ReturnsFalse()
        {
            // Act
            var result = await _noteService.UpdateNoteAsync(999, "New text");

            // Assert
            Assert.False(result);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task UpdateNoteAsync_WithInvalidText_ReturnsFalse(string invalidText)
        {
            // Arrange
            var addedNote = await _noteService.AddNoteAsync(1, "yetkili-1", "Original text", "Bilgi", false);

            // Act
            var result = await _noteService.UpdateNoteAsync(addedNote.NoteId, invalidText);

            // Assert
            Assert.False(result);
        }

        #endregion

        #region Delete Note Tests

        [Fact]
        public async Task DeleteNoteAsync_WithValidId_DeletesNoteSuccessfully()
        {
            // Arrange
            var addedNote = await _noteService.AddNoteAsync(1, "yetkili-1", "Test note", "Bilgi", false);

            // Act
            var result = await _noteService.DeleteNoteAsync(addedNote.NoteId);

            // Assert
            Assert.True(result);

            var deletedNote = await _noteService.GetNoteByIdAsync(addedNote.NoteId);
            Assert.Null(deletedNote); // Soft delete nedeniyle artık getirilemez
        }

        [Fact]
        public async Task DeleteNoteAsync_WithInvalidId_ReturnsFalse()
        {
            // Act
            var result = await _noteService.DeleteNoteAsync(999);

            // Assert
            Assert.False(result);
        }

        [Fact]
        public async Task SoftDeleteNoteAsync_WithValidId_SetsIsActiveFalse()
        {
            // Arrange
            var addedNote = await _noteService.AddNoteAsync(1, "yetkili-1", "Test note", "Bilgi", false);

            // Act
            var result = await _noteService.SoftDeleteNoteAsync(addedNote.NoteId);

            // Assert
            Assert.True(result);

            // Soft delete sonrası IsActive false olmalı
            var note = _context.RequestNotes.FirstOrDefault(n => n.NoteId == addedNote.NoteId);
            Assert.NotNull(note);
            Assert.False(note.IsActive);
            Assert.NotNull(note.DeletedAt);
        }

        [Fact]
        public async Task RestoreNoteAsync_WithValidId_RestoresNote()
        {
            // Arrange
            var addedNote = await _noteService.AddNoteAsync(1, "yetkili-1", "Test note", "Bilgi", false);
            await _noteService.SoftDeleteNoteAsync(addedNote.NoteId);

            // Act
            var result = await _noteService.RestoreNoteAsync(addedNote.NoteId);

            // Assert
            Assert.True(result);

            var restoredNote = await _noteService.GetNoteByIdAsync(addedNote.NoteId);
            Assert.NotNull(restoredNote);
            Assert.True(restoredNote.IsActive);
        }

        #endregion

        #region Permission Tests

        [Fact]
        public async Task CanAddNoteAsync_WithValidUser_ReturnsTrue()
        {
            // Arrange
            var requestId = 1;
            var userId = "yetkili-1"; // Talep oluşturan

            // Act
            var result = await _noteService.CanAddNoteAsync(requestId, userId);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public async Task CanAddNoteAsync_WithAssignedUser_ReturnsTrue()
        {
            // Arrange
            var requestId = 1;
            var userId = "standard-1"; // Talep atanan

            // Act
            var result = await _noteService.CanAddNoteAsync(requestId, userId);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public async Task CanAddNoteAsync_WithAdminUser_ReturnsTrue()
        {
            // Arrange
            var requestId = 1;
            var userId = "admin-1"; // Admin

            // Act
            var result = await _noteService.CanAddNoteAsync(requestId, userId);

            // Assert
            Assert.True(result);
        }

        [Fact]
        public async Task CanAddNoteAsync_WithUnauthorizedUser_ReturnsFalse()
        {
            // Arrange - Yetkisiz bir kullanıcı oluştur
            var unauthorizedUser = new User
            {
                Id = "unauthorized-1",
                UserName = "unauthorized",
                FullName = "Unauthorized User",
                UserRole = "Standard",
                IsActive = true
            };
            _context.Users.Add(unauthorizedUser);
            _context.SaveChanges();

            var requestId = 1;
            var userId = "unauthorized-1";

            // Act
            var result = await _noteService.CanAddNoteAsync(requestId, userId);

            // Assert
            Assert.False(result);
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
