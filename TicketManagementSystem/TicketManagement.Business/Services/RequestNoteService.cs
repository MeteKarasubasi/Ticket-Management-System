using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TicketManagement.Data.UnitOfWork;
using TicketManagement.Models.Entities;

namespace TicketManagement.Business.Services
{
    /// <summary>
    /// RequestNote servisi implementation'ı
    /// Talep not ekleme, listeleme ve yönetim işlevlerini gerçekleştirir
    /// </summary>
    public class RequestNoteService : IRequestNoteService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly INotificationService _notificationService;
        private readonly ILogger<RequestNoteService> _logger;

        public RequestNoteService(IUnitOfWork unitOfWork, INotificationService notificationService, ILogger<RequestNoteService> logger)
        {
            _unitOfWork = unitOfWork;
            _notificationService = notificationService;
            _logger = logger;
        }

        /// <summary>
        /// Belirtilen talep için tüm notları getirir
        /// </summary>
        public async Task<IEnumerable<RequestNote>> GetRequestNotesAsync(int requestId)
        {
            try
            {
                var notes = _unitOfWork.RequestNoteRepository
                    .GetAll()
                    .Where(n => n.RequestId == requestId)
                    .Include(n => n.AddedBy) // AddedBy navigation property'sini include et
                    .OrderByDescending(n => n.CreatedAt)
                    .ToList();

                return notes;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get notes for RequestId={RequestId}", requestId);
                return Enumerable.Empty<RequestNote>();
            }
        }

        /// <summary>
        /// Not ID'sine göre tek not getirir
        /// </summary>
        public async Task<RequestNote?> GetNoteByIdAsync(int noteId)
        {
            try
            {
                var note = _unitOfWork.RequestNoteRepository.GetById(noteId);
                // Soft deleted notları gizle
                if (note != null && !note.IsActive)
                    return null;
                
                return note;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get note with ID={NoteId}", noteId);
                return null;
            }
        }

        /// <summary>
        /// Yeni not ekler
        /// </summary>
        public async Task<RequestNote> AddNoteAsync(int requestId, string userId, string noteText, bool isPrivate = false, bool notifyAssignedUser = true)
        {
            try
            {
                // Input validation
                if (string.IsNullOrWhiteSpace(userId))
                    throw new ArgumentException("User ID cannot be null or empty", nameof(userId));
                
                if (string.IsNullOrWhiteSpace(noteText))
                    throw new ArgumentException("Note text cannot be null or empty", nameof(noteText));

                // Text uzunluk kontrolü ve kırpma (max 1000 karakter)
                if (noteText.Length > 1000)
                {
                    noteText = noteText.Substring(0, 997) + "..."; // 997 + 3 = 1000
                }

                // Talep var mı kontrol et
                var request = _unitOfWork.RequestRepository.GetById(requestId);
                if (request == null)
                {
                    throw new ArgumentException($"Request with ID {requestId} not found.", nameof(requestId));
                }

                var note = new RequestNote
                {
                    RequestId = requestId,
                    AddedById = userId,
                    NoteText = noteText,
                    CreatedAt = DateTime.Now,
                    IsPrivate = isPrivate,
                    IsActive = true
                };

                var savedNote = _unitOfWork.RequestNoteRepository.Add(note);
                await _unitOfWork.CommitAsync();

                _logger.LogInformation("Note added to RequestId={RequestId} by UserId={UserId}", requestId, userId);

                // Not ekleme bildirimi gönder (SYNC VERSION - TEST YAKLAŞIMI)
                if (notifyAssignedUser && savedNote.NoteId > 0 && !string.IsNullOrEmpty(request.AssignedToId))
                {
                    try
                    {
                        _logger.LogInformation("🔔 SYNC: Attempting new note notification for RequestId={RequestId}, NoteId={NoteId}", 
                            requestId, savedNote.NoteId);
                        
                        var result = await _notificationService.CreateNotificationAsync(
                            request.AssignedToId,
                            $"Yeni Not Eklendi: #{requestId}",
                            $"'{request.Title}' konulu talebin altına yeni bir not eklenmiştir. Lütfen inceleyin.",
                            "NewNote",
                            requestId,
                            $"/Request/Details/{requestId}"
                        );
                        
                        _logger.LogInformation("✅ SYNC: New note notification result={Result} for RequestId={RequestId}", 
                            result, requestId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "❌ SYNC: Failed to send new note notification for RequestId={RequestId}", requestId);
                    }
                }

                return savedNote;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add note to RequestId={RequestId}", requestId);
                throw;
            }
        }

        /// <summary>
        /// Not günceller (sadece ekleyen kişi güncelleyebilir)
        /// </summary>
        public async Task<RequestNote?> UpdateNoteAsync(int noteId, string userId, string newNoteText)
        {
            try
            {
                var note = _unitOfWork.RequestNoteRepository.GetById(noteId);
                if (note == null)
                {
                    _logger.LogWarning("Note with ID={NoteId} not found for update", noteId);
                    return null;
                }

                // Sadece ekleyen kişi güncelleyebilir
                if (note.AddedById != userId)
                {
                    _logger.LogWarning("User={UserId} tried to update note={NoteId} but is not the owner", userId, noteId);
                    return null;
                }

                note.NoteText = newNoteText;
                note.UpdatedAt = DateTime.Now;

                _unitOfWork.RequestNoteRepository.Update(note);
                await _unitOfWork.CommitAsync();

                _logger.LogInformation("Note={NoteId} updated by UserId={UserId}", noteId, userId);

                return note;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update note with ID={NoteId}", noteId);
                return null;
            }
        }

        /// <summary>
        /// Not siler (sadece ekleyen kişi veya admin silebilir)
        /// </summary>
        public async Task<bool> DeleteNoteAsync(int noteId, string userId, bool isAdmin = false)
        {
            try
            {
                var note = _unitOfWork.RequestNoteRepository.GetById(noteId);
                if (note == null)
                {
                    _logger.LogWarning("Note with ID={NoteId} not found for deletion", noteId);
                    return false;
                }

                // Sadece ekleyen kişi veya admin silebilir
                if (note.AddedById != userId && !isAdmin)
                {
                    _logger.LogWarning("User={UserId} tried to delete note={NoteId} but doesn't have permission", userId, noteId);
                    return false;
                }

                // Soft delete
                note.IsActive = false;
                note.DeletedAt = DateTime.Now;
                note.DeletedById = userId;

                _unitOfWork.RequestNoteRepository.Update(note);
                await _unitOfWork.CommitAsync();

                _logger.LogInformation("Note={NoteId} deleted by UserId={UserId} (Admin={IsAdmin})", noteId, userId, isAdmin);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete note with ID={NoteId}", noteId);
                return false;
            }
        }

        /// <summary>
        /// Kullanıcının belirtilen talep için not ekleme yetkisi var mı?
        /// </summary>
        public async Task<bool> CanAddNoteAsync(int requestId, string userId, string userRole)
        {
            try
            {
                // Admin ve Yetkili her zaman not ekleyebilir
                if (userRole == "Admin" || userRole == "Yetkili")
                {
                    return true;
                }

                // Talebi kontrol et
                var request = _unitOfWork.RequestRepository.GetById(requestId);
                if (request == null)
                {
                    return false;
                }

                // Standard kullanıcı sadece kendi oluşturduğu veya kendisine atanan taleplere not ekleyebilir
                return request.CreatedById == userId || request.AssignedToId == userId;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking note permission for RequestId={RequestId}, UserId={UserId}", requestId, userId);
                return false;
            }
        }

        /// <summary>
        /// Kullanıcının belirtilen notu görme yetkisi var mı?
        /// </summary>
        public async Task<bool> CanViewNoteAsync(int noteId, string userId, string userRole)
        {
            try
            {
                var note = _unitOfWork.RequestNoteRepository.GetById(noteId);
                if (note == null || !note.IsActive)
                {
                    return false;
                }

                // Admin her zaman görebilir
                if (userRole == "Admin")
                {
                    return true;
                }

                // Özel not ise sadece ekleyen kişi ve atanan kişi görebilir
                if (note.IsPrivate)
                {
                    var request = _unitOfWork.RequestRepository.GetById(note.RequestId);
                    if (request == null)
                    {
                        return false;
                    }

                    return note.AddedById == userId || 
                           request.CreatedById == userId || 
                           request.AssignedToId == userId;
                }

                // Genel not - yetkisiz kullanıcı da görebilir eğer talebe erişimi varsa
                return await CanAddNoteAsync(note.RequestId, userId, userRole);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error checking view permission for NoteId={NoteId}, UserId={UserId}", noteId, userId);
                return false;
            }
        }

        /// <summary>
        /// Son eklenen notları getirir (admin için dashboard)
        /// </summary>
        public async Task<IEnumerable<RequestNote>> GetRecentNotesAsync(int count = 10)
        {
            try
            {
                var recentNotes = _unitOfWork.RequestNoteRepository
                    .GetWhere(n => n.IsActive && !n.IsPrivate)
                    .OrderByDescending(n => n.CreatedAt)
                    .Take(count)
                    .ToList();

                return recentNotes;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get recent notes");
                return Enumerable.Empty<RequestNote>();
            }
        }

        /// <summary>
        /// Belirtilen kullanıcının eklediği notları getirir
        /// </summary>
        public async Task<IEnumerable<RequestNote>> GetUserNotesAsync(string userId, int pageNumber = 1, int pageSize = 20)
        {
            try
            {
                var userNotes = _unitOfWork.RequestNoteRepository
                    .GetWhere(n => n.AddedById == userId && n.IsActive)
                    .OrderByDescending(n => n.CreatedAt)
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToList();

                return userNotes;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get notes for UserId={UserId}", userId);
                return Enumerable.Empty<RequestNote>();
            }
        }

        /// <summary>
        /// Belirtilen tarih aralığında eklenen notları getirir
        /// </summary>
        public async Task<IEnumerable<RequestNote>> GetNotesByDateRangeAsync(DateTime startDate, DateTime endDate, int? requestId = null)
        {
            try
            {
                var query = _unitOfWork.RequestNoteRepository
                    .GetWhere(n => n.IsActive && 
                                  n.CreatedAt >= startDate && 
                                  n.CreatedAt <= endDate);

                if (requestId.HasValue)
                {
                    query = query.Where(n => n.RequestId == requestId.Value);
                }

                var notes = query
                    .OrderByDescending(n => n.CreatedAt)
                    .ToList();

                return notes;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get notes by date range: {StartDate} - {EndDate}", startDate, endDate);
                return Enumerable.Empty<RequestNote>();
            }
        }

        #region Test Compatibility Methods

        /// <summary>
        /// Alias for GetRequestNotesAsync (test compatibility)
        /// </summary>
        public async Task<IEnumerable<RequestNote>> GetNotesForRequestAsync(int requestId)
        {
            return await GetRequestNotesAsync(requestId);
        }

        /// <summary>
        /// Test compatible AddNoteAsync overload
        /// </summary>
        public async Task<RequestNote> AddNoteAsync(int requestId, string userId, string noteText, string noteType, bool isPrivate)
        {
            return await AddNoteAsync(requestId, userId, noteText, isPrivate, true);
        }

        /// <summary>
        /// Test compatible UpdateNoteAsync overload
        /// </summary>
        public async Task<bool> UpdateNoteAsync(int noteId, string newNoteText)
        {
            try
            {
                // Input validation
                if (string.IsNullOrWhiteSpace(newNoteText))
                    return false;
                var note = await _unitOfWork.RequestNoteRepository.GetByIdAsync(noteId);
                if (note == null || !note.IsActive)
                {
                    return false;
                }

                note.NoteText = newNoteText;
                note.UpdatedAt = DateTime.Now;
                
                _unitOfWork.RequestNoteRepository.Update(note);
                await _unitOfWork.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating note {NoteId}", noteId);
                return false;
            }
        }

        /// <summary>
        /// Test compatible DeleteNoteAsync overload
        /// </summary>
        public async Task<bool> DeleteNoteAsync(int noteId)
        {
            return await SoftDeleteNoteAsync(noteId);
        }

        /// <summary>
        /// Soft delete note (sets IsActive = false)
        /// </summary>
        public async Task<bool> SoftDeleteNoteAsync(int noteId)
        {
            try
            {
                var note = await _unitOfWork.RequestNoteRepository.GetByIdAsync(noteId);
                if (note == null)
                {
                    return false;
                }

                note.IsActive = false;
                note.DeletedAt = DateTime.Now;
                
                _unitOfWork.RequestNoteRepository.Update(note);
                await _unitOfWork.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error soft deleting note {NoteId}", noteId);
                return false;
            }
        }

        /// <summary>
        /// Restore soft deleted note (sets IsActive = true)
        /// </summary>
        public async Task<bool> RestoreNoteAsync(int noteId)
        {
            try
            {
                var note = await _unitOfWork.RequestNoteRepository.GetByIdAsync(noteId);
                if (note == null)
                {
                    return false;
                }

                note.IsActive = true;
                note.DeletedAt = null;
                
                _unitOfWork.RequestNoteRepository.Update(note);
                await _unitOfWork.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error restoring note {NoteId}", noteId);
                return false;
            }
        }

        /// <summary>
        /// Test compatible CanAddNoteAsync overload
        /// </summary>
        public async Task<bool> CanAddNoteAsync(int requestId, string userId)
        {
            // For test compatibility, assume user role from user data
            var user = await _unitOfWork.UserRepository.GetByIdAsync(userId);
            var userRole = user?.UserRole ?? "Standard";
            return await CanAddNoteAsync(requestId, userId, userRole);
        }

        #endregion
    }
}
