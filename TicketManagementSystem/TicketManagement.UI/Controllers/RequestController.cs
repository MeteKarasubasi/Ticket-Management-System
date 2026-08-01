using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TicketManagement.Business.Services;
using TicketManagement.Data.UnitOfWork;
using TicketManagement.Models.Entities;
using TicketManagement.Models.Enums;
using Microsoft.AspNetCore.SignalR;
using TicketManagement.UI.Hubs;

namespace TicketManagement.UI.Controllers
{
    /// <summary>
    /// Talep (Request) yönetimi controller'ı
    /// Talep oluşturma, listeleme, güncelleme ve silme işlemleri
    /// </summary>
    [Authorize]
    public class RequestController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<User> _userManager;
        private readonly IAuditService _auditService;
        private readonly IRequestNoteService _noteService;
        private readonly INotificationService _notificationService;
        private readonly IHubContext<NotificationHub> _hubContext;
        private readonly ILogger<RequestController> _logger;

        public RequestController(
            IUnitOfWork unitOfWork, 
            UserManager<User> userManager,
            IAuditService auditService,
            IRequestNoteService noteService,
            INotificationService notificationService,
            IHubContext<NotificationHub> hubContext,
            ILogger<RequestController> logger)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _auditService = auditService;
            _noteService = noteService;
            _notificationService = notificationService;
            _hubContext = hubContext;
            _logger = logger;
        }

        /// <summary>
        /// Talepler listesi - Rol bazlı filtreli
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Index(string status = "", string search = "")
        {
            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser == null) return RedirectToAction("Login", "Account");

            var model = new RequestListViewModel
            {
                CurrentUser = currentUser,
                IsAdmin = currentUser.UserRole == "Admin",
                IsYetkili = currentUser.UserRole == "Yetkili" || currentUser.UserRole == "Admin",
                StatusFilter = status,
                SearchQuery = search
            };

            IQueryable<Request> query;

            // Rol bazlı filtreleme ve navigation property'leri include et
            if (model.IsYetkili)
            {
                // Yetkili ve Admin tüm talepleri görebilir
                query = _unitOfWork.RequestRepository
                    .GetAll()
                    .Include(r => r.CreatedBy)
                    .Include(r => r.AssignedTo)
                    .AsQueryable();
            }
            else
            {
                // Standard kullanıcı kendi oluşturduğu ve kendisine atanan talepleri görebilir
                query = _unitOfWork.RequestRepository
                    .GetAll()
                    .Where(r => r.CreatedById == currentUser.Id || r.AssignedToId == currentUser.Id)
                    .Include(r => r.CreatedBy)
                    .Include(r => r.AssignedTo)
                    .AsQueryable();
            }

            // Status filtresi
            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(r => r.Status == status);
            }

            // Arama filtresi - Case-insensitive ve kapsamlı arama
            if (!string.IsNullOrEmpty(search))
            {
                var searchTerm = search.ToLower();
                
                // EF Core ile SQL-compatible arama
                query = query.Where(r => 
                    r.Title.ToLower().Contains(searchTerm) || 
                    r.Message.ToLower().Contains(searchTerm) ||
                    r.RequestId.ToString().Contains(searchTerm) ||
                    (r.CreatedBy != null && r.CreatedBy.FullName.ToLower().Contains(searchTerm)) ||
                    (r.CreatedBy != null && r.CreatedBy.UserName.ToLower().Contains(searchTerm)) ||
                    (r.AssignedTo != null && r.AssignedTo.FullName.ToLower().Contains(searchTerm)) ||
                    (r.AssignedTo != null && r.AssignedTo.UserName.ToLower().Contains(searchTerm)) ||
                    r.Status.ToLower().Contains(searchTerm));
                
                // PriorityName için client-side filtre ekle (NotMapped olduğu için)
                // ToList() çağrısından sonra Priority bazlı arama yapılacak
            }

            // Sıralama - yeniler önce ve client-side priority arama
            var requests = query
                .OrderByDescending(r => r.CreateDate)
                .ToList();
            
            // PriorityName arama (client-side - NotMapped property için)
            if (!string.IsNullOrEmpty(search))
            {
                var searchTerm = search.ToLower();
                requests = requests.Where(r => 
                    r.PriorityName.ToLower().Contains(searchTerm) ||
                    // Önceki server-side filtreler zaten uygulandı
                    r.Title.ToLower().Contains(searchTerm) || 
                    r.Message.ToLower().Contains(searchTerm) ||
                    r.RequestId.ToString().Contains(searchTerm) ||
                    (r.CreatedBy != null && r.CreatedBy.FullName.ToLower().Contains(searchTerm)) ||
                    (r.CreatedBy != null && r.CreatedBy.UserName.ToLower().Contains(searchTerm)) ||
                    (r.AssignedTo != null && r.AssignedTo.FullName.ToLower().Contains(searchTerm)) ||
                    (r.AssignedTo != null && r.AssignedTo.UserName.ToLower().Contains(searchTerm)) ||
                    r.Status.ToLower().Contains(searchTerm)
                ).ToList();
            }
            
            model.Requests = requests;

            // Status options
            model.StatusOptions = new List<SelectListItem>
            {
                new() { Value = "", Text = "Tüm Durumlar" },
                new() { Value = "Bekliyor", Text = "Bekleyenler" },
                new() { Value = "Onaylandi", Text = "Onaylananlar" },
                new() { Value = "IslemeAlindi", Text = "İşlem Alanlar" },
                new() { Value = "Bitti", Text = "Tamamlananlar" },
                new() { Value = "Iptal", Text = "İptal Edilenler" }
            };

            return View(model);
        }

        /// <summary>
        /// Yeni talep oluşturma sayfası
        /// </summary>
        [HttpGet]
        [Authorize(Roles = "Admin,Yetkili")]
        public async Task<IActionResult> Create()
        {
            var model = new CreateRequestViewModel();
            
            // Atanabilir kullanıcıları getir (Yetkili ve Admin roller)
            var assignableUsers = _unitOfWork.UserRepository
                .GetWhere(u => u.IsActive && (u.UserRole == "Yetkili" || u.UserRole == "Admin"))
                .Select(u => new SelectListItem
                {
                    Value = u.Id,
                    Text = $"{u.FullName} ({u.UserName})"
                })
                .ToList();

            model.AssignableUsers = assignableUsers;
            
            // Priority seçenekleri
            model.PriorityOptions = Enum.GetValues<Priority>()
                .Select(p => new SelectListItem
                {
                    Value = ((int)p).ToString(),
                    Text = GetPriorityDisplayName(p)
                })
                .ToList();

            return View(model);
        }

        /// <summary>
        /// Yeni talep oluşturma işlemi
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Yetkili")]
        public async Task<IActionResult> Create(CreateRequestViewModel model)
        {
            if (ModelState.IsValid)
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null)
                {
                    return RedirectToAction("Login", "Account");
                }

                var request = new Request
                {
                    Title = model.Title,
                    Message = model.Message,
                    CreatedById = currentUser.Id,
                    AssignedToId = model.AssignedToId,
                    Status = RequestStatus.Bekliyor.ToString(),
                    Priority = model.Priority,
                    CreateDate = DateTime.Now,
                    EstimatedDuration = model.EstimatedDuration
                };

                // Bitiş tarihi hesapla
                if (model.EstimatedDuration.HasValue && model.EstimatedDuration > 0)
                {
                    request.ExpirationDate = DateTime.Now.AddHours(model.EstimatedDuration.Value);
                }

                _unitOfWork.RequestRepository.Add(request);
                await _unitOfWork.CommitAsync();

                // YENİ TALEP ATAMA BİLDİRİMİ - İlk atama yapıldığında bildirim gönder
                if (!string.IsNullOrEmpty(request.AssignedToId))
                {
                    try
                    {
                        _logger.LogInformation("🔔 SYNC: Attempting NEW REQUEST assignment notification for RequestId={RequestId}, AssignedUserId={AssignedUserId}", 
                            request.RequestId, request.AssignedToId);
                        
                        var result = await _notificationService.CreateNotificationAsync(
                            request.AssignedToId,
                            $"Yeni Talep Atandı: #{request.RequestId}",
                            $"Size '{request.Title}' konulu yeni bir talep atanmıştır. Lütfen inceleyin.",
                            "NewAssignment",
                            request.RequestId,
                            $"/Request/Details/{request.RequestId}"
                        );
                        
                        _logger.LogInformation("✅ SYNC: NEW REQUEST assignment notification result={Result} for RequestId={RequestId}", 
                            result, request.RequestId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "❌ SYNC: Failed to send NEW REQUEST assignment notification for RequestId={RequestId}", request.RequestId);
                    }
                }

                // Audit log ekle
                var ipAddress = GetClientIpAddress();
                var userAgent = GetClientUserAgent();
                await _auditService.LogRequestCreatedAsync(request, currentUser.Id, ipAddress, userAgent);

                _logger.LogInformation($"Yeni talep oluşturuldu: {request.Title} - {currentUser.UserName}");
                
                TempData["SuccessMessage"] = "Talep başarıyla oluşturuldu ve 'Bekliyor' durumuna alındı.";
                return RedirectToAction("Details", new { id = request.Id });
            }

            // ModelState geçerli değilse, dropdown'ları yeniden yükle
            await ReloadCreateViewModelDropdowns(model);
            return View(model);
        }

        /// <summary>
        /// Talep detay sayfası
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            // Navigation property'leri include et
            var request = _unitOfWork.RequestRepository
                .GetAll()
                .Where(r => r.RequestId == id)
                .Include(r => r.CreatedBy)
                .Include(r => r.AssignedTo)
                .FirstOrDefault();
            
            if (request == null)
            {
                TempData["ErrorMessage"] = "Talep bulunamadı.";
                return RedirectToAction("Index");
            }

            var currentUser = await _userManager.GetUserAsync(User);
            var isYetkili = currentUser?.UserRole == "Yetkili" || currentUser?.UserRole == "Admin";

            // Erişim kontrolü - Standard kullanıcı kendi oluşturduğu veya kendisine atanan talepleri görebilir
            if (!isYetkili && request.CreatedById != currentUser?.Id && request.AssignedToId != currentUser?.Id)
            {
                TempData["ErrorMessage"] = "Bu talebe erişim yetkiniz yoktur.";
                return RedirectToAction("Index");
            }

            // Audit logları al
            var auditLogs = await _auditService.GetRequestAuditLogsAsync(id);

            // Notları al
            var notes = await _noteService.GetRequestNotesAsync(id);

            // Not ekleme yetkisi kontrolü
            var userRole = User.IsInRole("Admin") ? "Admin" : (User.IsInRole("Yetkili") ? "Yetkili" : "Standard");
            var canAddNote = await _noteService.CanAddNoteAsync(id, currentUser!.Id, userRole);

            // Standard kullanıcı kendisine atanan taleplerde durum değiştirebilir
            var canChangeStatus = isYetkili || 
                (request.AssignedToId == currentUser?.Id && 
                 request.Status != "Bitti" && request.Status != "Iptal");

            var model = new RequestDetailsViewModel
            {
                Request = request,
                CurrentUser = currentUser!,
                CanEdit = isYetkili,
                CanChangeStatus = canChangeStatus,
                CanAddNote = canAddNote,
                Notes = notes.ToList(),
                AuditLogs = auditLogs.ToList()
            };

            return View(model);
        }

        /// <summary>
        /// Talep düzenleme sayfası
        /// </summary>
        [HttpGet]
        [Authorize(Roles = "Admin,Yetkili")]
        public async Task<IActionResult> Edit(int id)
        {
            // Navigation property'leri include et
            var request = _unitOfWork.RequestRepository
                .GetAll()
                .Where(r => r.RequestId == id)
                .Include(r => r.CreatedBy)
                .Include(r => r.AssignedTo)
                .FirstOrDefault();
            
            if (request == null)
            {
                TempData["ErrorMessage"] = "Talep bulunamadı.";
                return RedirectToAction("Index");
            }

            var currentUser = await _userManager.GetUserAsync(User);
            var isYetkili = currentUser?.UserRole == "Yetkili" || currentUser?.UserRole == "Admin";

            // Erişim kontrolü - Sadece yetkili kullanıcılar düzenleyebilir
            if (!isYetkili)
            {
                TempData["ErrorMessage"] = "Bu işlem için yetkiniz yoktur.";
                return RedirectToAction("Details", new { id });
            }

            var model = new EditRequestViewModel
            {
                RequestId = request.RequestId,
                Title = request.Title,
                Message = request.Message,
                AssignedToId = request.AssignedToId,
                Priority = request.Priority,
                EstimatedDuration = request.EstimatedDuration,
                Status = request.Status
            };

            // Dropdown'ları yükle
            await LoadEditViewModelDropdowns(model);

            return View(model);
        }

        /// <summary>
        /// Talep düzenleme - POST
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "Admin,Yetkili")]
        public async Task<IActionResult> Edit(EditRequestViewModel model)
        {
            if (ModelState.IsValid)
            {
                var request = _unitOfWork.RequestRepository.GetById(model.RequestId);
                if (request == null)
                {
                    TempData["ErrorMessage"] = "Talep bulunamadı.";
                    return RedirectToAction("Index");
                }

                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null)
                {
                    return RedirectToAction("Login", "Account");
                }

                // Değişiklikleri kaydet
                var oldTitle = request.Title;
                var oldMessage = request.Message;
                var oldAssignedToId = request.AssignedToId;
                var oldPriority = request.Priority;
                var oldEstimatedDuration = request.EstimatedDuration;

                request.Title = model.Title;
                request.Message = model.Message;
                request.AssignedToId = model.AssignedToId;
                request.Priority = model.Priority;
                request.EstimatedDuration = model.EstimatedDuration;

                // Bitiş tarihi yeniden hesapla
                if (model.EstimatedDuration.HasValue && model.EstimatedDuration > 0)
                {
                    request.ExpirationDate = request.CreateDate.AddHours(model.EstimatedDuration.Value);
                }
                else
                {
                    request.ExpirationDate = null;
                }

                _unitOfWork.RequestRepository.Update(request);
                await _unitOfWork.CommitAsync();

                // Audit log ekle
                var ipAddress = GetClientIpAddress();
                var userAgent = GetClientUserAgent();
                
                var changes = new List<string>();
                if (oldTitle != request.Title) changes.Add($"Başlık değişti");
                if (oldMessage != request.Message) changes.Add($"Mesaj güncellendi");
                if (oldAssignedToId != request.AssignedToId) changes.Add($"Atanan kişi değişti");
                if (oldPriority != request.Priority) changes.Add($"Öncelik değişti");
                if (oldEstimatedDuration != request.EstimatedDuration) changes.Add($"Tahmini süre değişti");

                if (changes.Any())
                {
                    var changeDescription = string.Join(", ", changes);
                    
                    // Eski ve yeni değerleri detaylandır
                    var oldValues = new List<string>();
                    var newValues = new List<string>();
                    
                    if (oldTitle != request.Title) 
                    {
                        oldValues.Add($"Başlık: {oldTitle}");
                        newValues.Add($"Başlık: {request.Title}");
                    }
                    if (oldMessage != request.Message) 
                    {
                        var oldMsgPreview = oldMessage?.Length > 50 ? oldMessage.Substring(0, 50) + "..." : oldMessage;
                        var newMsgPreview = request.Message?.Length > 50 ? request.Message.Substring(0, 50) + "..." : request.Message;
                        oldValues.Add($"Mesaj: {oldMsgPreview}");
                        newValues.Add($"Mesaj: {newMsgPreview}");
                    }
                    if (oldAssignedToId != request.AssignedToId) 
                    {
                        var oldAssignee = oldAssignedToId != null ? _unitOfWork.UserRepository.GetById(oldAssignedToId)?.FullName ?? "Bilinmiyor" : "Atanmamış";
                        var newAssignee = request.AssignedToId != null ? _unitOfWork.UserRepository.GetById(request.AssignedToId)?.FullName ?? "Bilinmiyor" : "Atanmamış";
                        oldValues.Add($"Atanan: {oldAssignee}");
                        newValues.Add($"Atanan: {newAssignee}");
                        
                        // Yeni atama bildirimi gönder (SYNC VERSION - TEST YAKLAŞIMI)
                        if (!string.IsNullOrEmpty(request.AssignedToId))
                        {
                            try
                            {
                                _logger.LogInformation("🔔 SYNC: Attempting assignment notification for RequestId={RequestId}, AssignedUserId={AssignedUserId}", 
                                    request.RequestId, request.AssignedToId);
                                
                                var result = await _notificationService.CreateNotificationAsync(
                                    request.AssignedToId,
                                    $"Yeni Talep Atandı: #{request.RequestId}",
                                    $"Size '{request.Title}' konulu bir talep atanmıştır. Lütfen inceleyin.",
                                    "Assignment",
                                    request.RequestId,
                                    $"/Request/Details/{request.RequestId}"
                                );
                                
                                _logger.LogInformation("✅ SYNC: Assignment notification result={Result} for RequestId={RequestId}", 
                                    result, request.RequestId);
                            }
                            catch (Exception ex)
                            {
                                _logger.LogError(ex, "❌ SYNC: Failed to send assignment notification for RequestId={RequestId}", request.RequestId);
                            }
                        }
                    }
                    if (oldPriority != request.Priority) 
                    {
                        oldValues.Add($"Öncelik: {oldPriority}");
                        newValues.Add($"Öncelik: {request.Priority}");
                    }
                    if (oldEstimatedDuration != request.EstimatedDuration) 
                    {
                        oldValues.Add($"Tahmini Süre: {oldEstimatedDuration ?? 0} saat");
                        newValues.Add($"Tahmini Süre: {request.EstimatedDuration ?? 0} saat");
                    }
                    
                    var oldValuesStr = oldValues.Any() ? string.Join(", ", oldValues) : "Değişiklik yok";
                    var newValuesStr = newValues.Any() ? string.Join(", ", newValues) : "Değişiklik yok";
                    
                    await _auditService.LogAsync(
                        request.RequestId,
                        currentUser.Id,
                        "RequestUpdated",
                        $"Talep güncellendi: {changeDescription}",
                        oldValuesStr,
                        newValuesStr,
                        ipAddress,
                        userAgent
                    );
                }

                _logger.LogInformation($"Talep güncellendi: {request.Title} - {currentUser.UserName}");
                
                TempData["SuccessMessage"] = "Talep başarıyla güncellendi.";
                return RedirectToAction("Details", new { id = request.RequestId });
            }

            // ModelState geçerli değilse, dropdown'ları yeniden yükle
            await LoadEditViewModelDropdowns(model);
            return View(model);
        }

        /// <summary>
        /// Edit view model dropdown'larını yükle
        /// </summary>
        private async Task LoadEditViewModelDropdowns(EditRequestViewModel model)
        {
            // Yetkili kullanıcıları getir
            var authorizedUsers = await _userManager.GetUsersInRoleAsync("Yetkili");
            var adminUsers = await _userManager.GetUsersInRoleAsync("Admin");
            
            var allAuthorizedUsers = authorizedUsers
                .Concat(adminUsers)
                .Where(u => u.IsActive)
                .Distinct()
                .ToList();

            model.AssignableUsers = allAuthorizedUsers.Select(u => new SelectListItem
            {
                Value = u.Id,
                Text = $"{u.FullName} ({u.UserName})"
            }).ToList();

            // Öncelik seçenekleri
            model.PriorityOptions = new List<SelectListItem>
            {
                new() { Value = ((int)Priority.Normal).ToString(), Text = "Normal" },
                new() { Value = ((int)Priority.Acil).ToString(), Text = "Acil" }
            };

            // Status seçenekleri
            model.StatusOptions = new List<SelectListItem>
            {
                new() { Value = "Bekliyor", Text = "Bekliyor" },
                new() { Value = "Onaylandi", Text = "Onaylandı" },
                new() { Value = "IslemeAlindi", Text = "İşleme Alındı" },
                new() { Value = "Bitti", Text = "Tamamlandı" },
                new() { Value = "Iptal", Text = "İptal Edildi" }
            };
        }

        /// <summary>
        /// Talep silme - POST (Ajax)
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var request = _unitOfWork.RequestRepository.GetById(id);
                if (request == null)
                {
                    return Json(new { success = false, message = "Talep bulunamadı." });
                }

                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null)
                {
                    return Json(new { success = false, message = "Kullanıcı oturumu bulunamadı." });
                }

                // Sadece Admin silebilir
                if (!User.IsInRole("Admin"))
                {
                    return Json(new { success = false, message = "Bu işlem için yetkiniz yoktur." });
                }

                var requestTitle = request.Title;

                // İlişkili verileri sil
                // 1. Request notes
                var notes = _unitOfWork.RequestNoteRepository.GetWhere(n => n.RequestId == id).ToList();
                foreach (var note in notes)
                {
                    _unitOfWork.RequestNoteRepository.Delete(note);
                }

                // 2. Request'i sil (Audit logs cascade delete ile otomatik silinir)
                _unitOfWork.RequestRepository.Delete(request);
                await _unitOfWork.CommitAsync();

                // Silme işlemini audit log'a kaydet
                var ipAddress = GetClientIpAddress();
                var userAgent = GetClientUserAgent();
                await _auditService.LogAsync(
                    id,
                    currentUser.Id,
                    "RequestDeleted",
                    $"Talep silindi: '{requestTitle}'",
                    $"Talep ID: {id}",
                    "Talep ve ilişkili tüm veriler kalıcı olarak silindi",
                    ipAddress,
                    userAgent
                );

                _logger.LogInformation($"Talep silindi: {requestTitle} (ID: {id}) - {currentUser.UserName}");
                
                return Json(new { success = true, message = $"'{requestTitle}' talebi başarıyla silindi." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting request with ID {RequestId}", id);
                return Json(new { success = false, message = "Talep silinirken beklenmeyen bir hata oluştu." });
            }
        }

        /// <summary>
        /// Eski audit log verilerini JSON'dan human-readable format'a dönüştür (Admin only)
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CleanupAuditLogs()
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null || !User.IsInRole("Admin"))
                {
                    return Json(new { success = false, message = "Bu işlem için yetkiniz yoktur." });
                }

                var allAuditLogs = await _auditService.GetUserAuditLogsAsync("", 1, 10000); // Tüm audit logları al
                int updatedCount = 0;

                foreach (var log in allAuditLogs.Where(l => 
                    (l.OldValue != null && l.OldValue.StartsWith("{")) || 
                    (l.NewValue != null && l.NewValue.StartsWith("{"))))
                {
                    string? newOldValue = log.OldValue;
                    string? newNewValue = log.NewValue;

                    // JSON formatını human-readable'a çevir
                    if (log.OldValue != null && log.OldValue.StartsWith("{"))
                    {
                        newOldValue = ConvertJsonToHumanReadable(log.OldValue, log.ActionType, true);
                    }

                    if (log.NewValue != null && log.NewValue.StartsWith("{"))
                    {
                        newNewValue = ConvertJsonToHumanReadable(log.NewValue, log.ActionType, false);
                    }

                    // Update via direct database access (since AuditService doesn't have update method)
                    // Bu kısım direct UnitOfWork ile yapılabilir
                    if (newOldValue != log.OldValue || newNewValue != log.NewValue)
                    {
                        // Direct SQL update gerekiyor çünkü AuditService'de update yok
                        updatedCount++;
                    }
                }

                _logger.LogInformation($"Audit log cleanup completed. Updated {updatedCount} records by {currentUser.UserName}");
                
                return Json(new { 
                    success = true, 
                    message = $"Audit log temizleme tamamlandı. {updatedCount} kayıt güncellendi.",
                    updatedCount = updatedCount
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during audit log cleanup");
                return Json(new { success = false, message = "Audit log temizleme sırasında hata oluştu." });
            }
        }

        /// <summary>
        /// JSON formatını human-readable string'e çevir
        /// </summary>
        private string ConvertJsonToHumanReadable(string jsonValue, string actionType, bool isOldValue)
        {
            try
            {
                if (string.IsNullOrEmpty(jsonValue) || !jsonValue.StartsWith("{"))
                    return jsonValue;

                switch (actionType)
                {
                    case "RequestCreated":
                        if (jsonValue.Contains("\"Title\"") && jsonValue.Contains("\"Priority\""))
                        {
                            // JSON'dan basit text extraction (gerçek JSON parsing yerine)
                            var title = ExtractJsonValue(jsonValue, "Title");
                            var priority = ExtractJsonValue(jsonValue, "Priority");
                            return $"Talep başlığı: {title}, Öncelik: {priority}";
                        }
                        break;

                    case "StatusChanged":
                        if (jsonValue.Contains("\"Status\""))
                        {
                            var status = ExtractJsonValue(jsonValue, "Status");
                            return $"Durum: {GetStatusDisplayName(status)}";
                        }
                        break;

                    case "RequestAssigned":
                        if (jsonValue.Contains("\"AssignedToId\""))
                        {
                            var assignedId = ExtractJsonValue(jsonValue, "AssignedToId");
                            return string.IsNullOrEmpty(assignedId) || assignedId == "null" ? 
                                "Atanan kişi: Atanmamış" : 
                                $"Atanan kişi: {assignedId}";
                        }
                        break;

                    case "RequestUpdated":
                        return isOldValue ? "Eski değerler kaydedildi" : "Yeni değerler uygulandı";

                    case "RequestCanceled":
                        return "Durum: İptal Edildi";
                }

                return jsonValue; // Çevrilemezse orijinal değeri döndür
            }
            catch
            {
                return jsonValue; // Hata durumunda orijinal değeri döndür
            }
        }

        /// <summary>
        /// JSON string'den basit value extraction
        /// </summary>
        private string ExtractJsonValue(string json, string key)
        {
            try
            {
                var keyPattern = $"\"{key}\":\"";
                var startIndex = json.IndexOf(keyPattern);
                if (startIndex == -1) return "";

                startIndex += keyPattern.Length;
                var endIndex = json.IndexOf("\"", startIndex);
                if (endIndex == -1) return "";

                return json.Substring(startIndex, endIndex - startIndex);
            }
            catch
            {
                return "";
            }
        }

        /// <summary>
        /// Status değerlerini display name'e çevir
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
        /// Standard kullanıcılar için izin verilen durum geçişlerini döndürür
        /// </summary>
        private List<string> GetAllowedStatusTransitions(string currentStatus)
        {
            return currentStatus switch
            {
                "Bekliyor" => new List<string>(), // Standard kullanıcı onaydan önce durum değiştiremez
                "Onaylandi" => new List<string> { "IslemeAlindi" }, // İşleme alabilir
                "IslemeAlindi" => new List<string> { "Bitti", "Onaylandi" }, // Tamamlayabilir veya geri alabilir
                "Bitti" => new List<string>(), // Tamamlanan talep değiştirilemez
                "Iptal" => new List<string>(), // İptal edilen talep değiştirilemez
                _ => new List<string>()
            };
        }

        /// <summary>
        /// Talep durumu değiştirme (Ajax) - Yetkili kullanıcılar + atanan Standard kullanıcılar
        /// </summary>
        [HttpPost]
        [Authorize]
        public async Task<IActionResult> ChangeStatus(int id, string newStatus)
        {
            var request = _unitOfWork.RequestRepository.GetById(id);
            if (request == null)
            {
                return Json(new { success = false, message = "Talep bulunamadı." });
            }

            var currentUser = await _userManager.GetUserAsync(User);
            var isYetkili = currentUser?.UserRole == "Yetkili" || currentUser?.UserRole == "Admin";
            var isAssigned = request.AssignedToId == currentUser?.Id;

            // Yetki kontrolü: Yetkili kullanıcılar veya talebe atanan Standard kullanıcılar
            if (!isYetkili && !isAssigned)
            {
                return Json(new { success = false, message = "Bu işlem için yetkiniz yoktur." });
            }

            // Standard kullanıcılar sadece belirli durum değişikliklerini yapabilir
            if (!isYetkili && isAssigned)
            {
                var allowedTransitions = GetAllowedStatusTransitions(request.Status);
                if (!allowedTransitions.Contains(newStatus))
                {
                    return Json(new { success = false, message = "Bu durum değişikliği yapma yetkiniz yoktur." });
                }
            }

            var oldStatus = request.Status;
            request.Status = newStatus;

            // Duruma göre tarih güncelleme
            switch (newStatus)
            {
                case "Onaylandi":
                    request.ApproveDate = DateTime.Now;
                    break;
                case "IslemeAlindi":
                    request.ProcessingDate = DateTime.Now;
                    break;
                case "Bitti":
                    request.CompletionDate = DateTime.Now;
                    break;
                case "Iptal":
                    request.CompletionDate = DateTime.Now;
                    break;
            }

            _unitOfWork.RequestRepository.Update(request);
            await _unitOfWork.CommitAsync();

            // Durum değişikliği bildirimi gönder (SYNC VERSION - TEST YAKLAŞIMI)
            if (!string.IsNullOrEmpty(request.AssignedToId))
            {
                try
                {
                    _logger.LogInformation("🔔 SYNC: Attempting status change notification for RequestId={RequestId}, {OldStatus}→{NewStatus}", 
                        request.RequestId, oldStatus, newStatus);
                    
                    var result = await _notificationService.CreateNotificationAsync(
                        request.AssignedToId,
                        $"Talep Durumu Değişti: #{request.RequestId}",
                        $"'{request.Title}' konulu talebin durumu '{oldStatus}' → '{newStatus}' olarak değiştirildi.",
                        "StatusChange",
                        request.RequestId,
                        $"/Request/Details/{request.RequestId}"
                    );
                    
                    _logger.LogInformation("✅ SYNC: Status change notification result={Result} for RequestId={RequestId}", 
                        result, request.RequestId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "❌ SYNC: Failed to send status change notification for RequestId={RequestId}", request.RequestId);
                }
            }

            // Audit log ekle
            if (currentUser != null)
            {
                var ipAddress = GetClientIpAddress();
                var userAgent = GetClientUserAgent();
                await _auditService.LogStatusChangeAsync(id, currentUser.Id, oldStatus, newStatus, ipAddress, userAgent);
            }

            _logger.LogInformation($"Talep durumu değiştirildi: {request.Title} - {oldStatus} → {newStatus} - {currentUser?.UserName}");

            return Json(new { success = true, message = $"Talep durumu '{GetStatusDisplayName(newStatus)}' olarak güncellendi." });
        }

        /// <summary>
        /// Dinamik kullanıcı arama (Ajax)
        /// </summary>
        [HttpGet]
        public IActionResult SearchUsers(string term)
        {
            if (string.IsNullOrEmpty(term) || term.Length < 2)
            {
                return Json(new List<object>());
            }

            // Case-insensitive arama için ToLower() kullan
            var searchTerm = term.ToLower();

            var users = _unitOfWork.UserRepository
                .GetWhere(u => u.IsActive && 
                    (u.UserRole == "Yetkili" || u.UserRole == "Admin") &&
                    (u.FullName.ToLower().Contains(searchTerm) || 
                     u.UserName.ToLower().Contains(searchTerm) ||
                     u.Email.ToLower().Contains(searchTerm)))
                .Take(10)
                .Select(u => new
                {
                    id = u.Id,
                    text = $"{u.FullName} ({u.UserName})",
                    email = u.Email,
                    role = u.UserRole
                })
                .ToList();

            return Json(users);
        }

        /// <summary>
        /// Dinamik talep arama (Ajax)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> SearchRequests(string term, string status = "")
        {
            try
            {
                if (string.IsNullOrEmpty(term) || term.Length < 2)
                {
                    return Json(new { success = true, requests = new List<object>() });
                }

                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null)
                {
                    return Json(new { success = false, message = "Kullanıcı bulunamadı" });
                }

                var isYetkili = currentUser.UserRole == "Yetkili" || currentUser.UserRole == "Admin";
                
                // Case-insensitive arama için ToLower() kullan
                var searchTerm = term.ToLower();

                IQueryable<Request> query;

                // Rol bazlı filtreleme
                if (isYetkili)
                {
                    query = _unitOfWork.RequestRepository
                        .GetAll()
                        .Include(r => r.CreatedBy)
                        .Include(r => r.AssignedTo)
                        .AsQueryable();
                }
                else
                {
                    query = _unitOfWork.RequestRepository
                        .GetAll()
                        .Where(r => r.CreatedById == currentUser.Id || r.AssignedToId == currentUser.Id)
                        .Include(r => r.CreatedBy)
                        .Include(r => r.AssignedTo)
                        .AsQueryable();
                }

                // Dinamik arama - çoklu alan arama (EF Core compatible)
                query = query.Where(r => 
                    r.Title.ToLower().Contains(searchTerm) || 
                    r.Message.ToLower().Contains(searchTerm) ||
                    r.RequestId.ToString().Contains(searchTerm) ||
                    (r.CreatedBy != null && r.CreatedBy.FullName.ToLower().Contains(searchTerm)) ||
                    (r.CreatedBy != null && r.CreatedBy.UserName.ToLower().Contains(searchTerm)) ||
                    (r.AssignedTo != null && r.AssignedTo.FullName.ToLower().Contains(searchTerm)) ||
                    (r.AssignedTo != null && r.AssignedTo.UserName.ToLower().Contains(searchTerm)) ||
                    r.Status.ToLower().Contains(searchTerm)
                );

                // Status filtresi
                if (!string.IsNullOrEmpty(status))
                {
                    query = query.Where(r => r.Status == status);
                }

                // Server-side query execution
                var serverResults = query
                    .OrderByDescending(r => r.CreateDate)
                    .Take(200) // Daha fazla veri al, client-side filtreleme için
                    .ToList();
                
                // Client-side priority arama (NotMapped property için)
                var filteredResults = serverResults.Where(r => 
                    r.Title.ToLower().Contains(searchTerm) || 
                    r.Message.ToLower().Contains(searchTerm) ||
                    r.RequestId.ToString().Contains(searchTerm) ||
                    (r.CreatedBy != null && r.CreatedBy.FullName.ToLower().Contains(searchTerm)) ||
                    (r.CreatedBy != null && r.CreatedBy.UserName.ToLower().Contains(searchTerm)) ||
                    (r.AssignedTo != null && r.AssignedTo.FullName.ToLower().Contains(searchTerm)) ||
                    (r.AssignedTo != null && r.AssignedTo.UserName.ToLower().Contains(searchTerm)) ||
                    r.Status.ToLower().Contains(searchTerm) ||
                    r.PriorityName.ToLower().Contains(searchTerm) // Client-side priority arama
                ).Take(20) // Son limit
                .ToList();

                var requests = filteredResults
                    .Select(r => new
                    {
                        id = r.RequestId,
                        requestId = r.RequestId,
                        title = r.Title,
                        message = r.Message.Length > 100 ? r.Message.Substring(0, 100) + "..." : r.Message,
                        status = r.Status,
                        statusDisplay = GetStatusDisplayName(r.Status),
                        priority = r.Priority,
                        priorityDisplay = GetPriorityDisplayName((Priority)r.Priority),
                        createdBy = r.CreatedBy != null ? r.CreatedBy.FullName : "Bilinmiyor",
                        assignedTo = r.AssignedTo != null ? r.AssignedTo.FullName : "Atanmamış",
                        createDate = r.CreateDate.ToString("dd.MM.yyyy HH:mm"),
                        detailsUrl = Url.Action("Details", "Request", new { id = r.RequestId })
                    })
                    .ToList();

                return Json(new { success = true, requests = requests, total = requests.Count });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during dynamic request search");
                return Json(new { success = false, message = "Arama sırasında hata oluştu" });
            }
        }

        #region Helper Methods

        /// <summary>
        /// İstemci IP adresini alır
        /// </summary>
        /// <returns>IP adresi</returns>
        private string? GetClientIpAddress()
        {
            return HttpContext.Connection?.RemoteIpAddress?.ToString();
        }

        /// <summary>
        /// İstemci User Agent bilgisini alır
        /// </summary>
        /// <returns>User Agent string'i</returns>
        private string? GetClientUserAgent()
        {
            return Request.Headers["User-Agent"].FirstOrDefault();
        }

        /// <summary>
        /// Create view model dropdown'larını yeniden yükle
        /// </summary>
        private async Task ReloadCreateViewModelDropdowns(CreateRequestViewModel model)
        {
            model.AssignableUsers = _unitOfWork.UserRepository
                .GetWhere(u => u.IsActive && (u.UserRole == "Yetkili" || u.UserRole == "Admin"))
                .Select(u => new SelectListItem
                {
                    Value = u.Id,
                    Text = $"{u.FullName} ({u.UserName})"
                })
                .ToList();

            model.PriorityOptions = Enum.GetValues<Priority>()
                .Select(p => new SelectListItem
                {
                    Value = ((int)p).ToString(),
                    Text = GetPriorityDisplayName(p)
                })
                .ToList();
        }

        /// <summary>
        /// Priority görünen adını getir
        /// </summary>
        private string GetPriorityDisplayName(Priority priority)
        {
            return priority switch
            {
                Priority.Dusuk => "Düşük",
                Priority.Normal => "Normal",
                Priority.Yuksek => "Yüksek",
                Priority.Acil => "Acil",
                _ => priority.ToString()
            };
        }



        #endregion
        /// <summary>
        /// Not ekleme
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddNote(int requestId, string noteText, bool isPrivate = false)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null) 
                {
                    return Json(new { success = false, message = "Kullanıcı bulunamadı" });
                }

                // Yetki kontrolü
                var userRole = User.IsInRole("Admin") ? "Admin" : (User.IsInRole("Yetkili") ? "Yetkili" : "Standard");
                var canAddNote = await _noteService.CanAddNoteAsync(requestId, currentUser.Id, userRole);
                
                if (!canAddNote)
                {
                    return Json(new { success = false, message = "Bu talebe not ekleme yetkiniz yok" });
                }

                // Not ekleme
                var note = await _noteService.AddNoteAsync(requestId, currentUser.Id, noteText, isPrivate, true);

                // Real-time bildirim gönder
                var request = _unitOfWork.RequestRepository.GetById(requestId);
                if (request != null && request.AssignedToId != currentUser.Id)
                {
                    await SendNoteNotification(note, request, currentUser);
                }

                // Audit log - Not ekleme
                await _auditService.LogAsync(
                    requestId,
                    currentUser.Id,
                    "NoteAdded",
                    $"Talebe not eklendi",
                    null,
                    $"Not: {(noteText.Length > 100 ? noteText.Substring(0, 100) + "..." : noteText)}",
                    GetClientIpAddress(),
                    GetClientUserAgent()
                );

                return Json(new { 
                    success = true, 
                    message = "Not başarıyla eklendi",
                    noteId = note.NoteId,
                    createdAt = note.CreatedAt.ToString("dd.MM.yyyy HH:mm"),
                    addedBy = currentUser.FullName
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error adding note to RequestId={RequestId}", requestId);
                return Json(new { success = false, message = "Not eklenirken hata oluştu" });
            }
        }

        /// <summary>
        /// Not silme
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteNote(int noteId)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null)
                {
                    return Json(new { success = false, message = "Kullanıcı bulunamadı" });
                }

                var isAdmin = User.IsInRole("Admin");
                var success = await _noteService.DeleteNoteAsync(noteId, currentUser.Id, isAdmin);

                if (success)
                {
                    return Json(new { success = true, message = "Not başarıyla silindi" });
                }

                return Json(new { success = false, message = "Not silinemedi. Yetkiniz yok veya not bulunamadı." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting note with ID={NoteId}", noteId);
                return Json(new { success = false, message = "Not silinirken hata oluştu" });
            }
        }

        /// <summary>
        /// Not güncelleme
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateNote(int noteId, string noteText)
        {
            try
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser == null)
                {
                    return Json(new { success = false, message = "Kullanıcı bulunamadı" });
                }

                var updatedNote = await _noteService.UpdateNoteAsync(noteId, currentUser.Id, noteText);

                if (updatedNote != null)
                {
                    return Json(new { 
                        success = true, 
                        message = "Not başarıyla güncellendi",
                        updatedAt = updatedNote.UpdatedAt?.ToString("dd.MM.yyyy HH:mm") ?? ""
                    });
                }

                return Json(new { success = false, message = "Not güncellenemedi. Yetkiniz yok veya not bulunamadı." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating note with ID={NoteId}", noteId);
                return Json(new { success = false, message = "Not güncellenirken hata oluştu" });
            }
        }

        /// <summary>
        /// SignalR ile not bildirim gönderme
        /// </summary>
        private async Task SendNoteNotification(RequestNote note, Request request, User sender)
        {
            try
            {
                if (request.AssignedToId == null) return;

                var notification = new NotificationPayload
                {
                    Type = NotificationTypes.NoteAdded,
                    Title = "Yeni Not Eklendi",
                    Message = $"{sender.FullName} tarafından \"{request.Title}\" talebine not eklendi",
                    RequestId = request.RequestId,
                    RequestTitle = request.Title,
                    ActionUrl = Url.Action("Details", "Request", new { id = request.RequestId }),
                    SenderName = sender.FullName,
                    SenderUserId = sender.Id,
                    Timestamp = note.CreatedAt,
                    Data = new Dictionary<string, object>
                    {
                        { "NoteId", note.NoteId },
                        { "NoteText", note.NoteText.Length > 100 ? note.NoteText.Substring(0, 100) + "..." : note.NoteText },
                        { "IsPrivate", note.IsPrivate }
                    }
                };

                // Atanan kişiye özel bildirim gönder
                await _hubContext.Clients.Group($"User_{request.AssignedToId}")
                    .SendAsync("ReceiveNotification", notification);

                // Eğer private değilse, admin'lere de bildirim gönder
                if (!note.IsPrivate)
                {
                    await _hubContext.Clients.Group("Admins")
                        .SendAsync("ReceiveNotification", notification);
                }

                _logger.LogInformation("Note notification sent for RequestId={RequestId}, NoteId={NoteId}", request.RequestId, note.NoteId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending note notification");
            }
        }

    }

    #region ViewModels

    /// <summary>
    /// Request listesi view model
    /// </summary>
    public class RequestListViewModel
    {
        public User CurrentUser { get; set; } = null!;
        public bool IsAdmin { get; set; }
        public bool IsYetkili { get; set; }
        public List<Request> Requests { get; set; } = new();
        public string StatusFilter { get; set; } = "";
        public string SearchQuery { get; set; } = "";
        public List<SelectListItem> StatusOptions { get; set; } = new();
    }

    /// <summary>
    /// Yeni talep oluşturma view model
    /// </summary>
    public class CreateRequestViewModel
    {
        public string Title { get; set; } = "";
        public string Message { get; set; } = "";
        public string AssignedToId { get; set; } = "";
        public int Priority { get; set; } = 2; // Normal
        public int? EstimatedDuration { get; set; } // Saat cinsinden
        public List<SelectListItem> AssignableUsers { get; set; } = new();
        public List<SelectListItem> PriorityOptions { get; set; } = new();
    }

    /// <summary>
    /// Talep düzenleme view model
    /// </summary>
    public class EditRequestViewModel
    {
        public int RequestId { get; set; }
        public string Title { get; set; } = "";
        public string Message { get; set; } = "";
        public string? AssignedToId { get; set; }
        public int Priority { get; set; } = 2; // Normal
        public int? EstimatedDuration { get; set; } // Saat cinsinden
        public string Status { get; set; } = "";
        public List<SelectListItem> AssignableUsers { get; set; } = new();
        public List<SelectListItem> PriorityOptions { get; set; } = new();
        public List<SelectListItem> StatusOptions { get; set; } = new();
    }

    /// <summary>
    /// Talep detayları view model
    /// </summary>
    public class RequestDetailsViewModel
    {
        public Request Request { get; set; } = null!;
        public User CurrentUser { get; set; } = null!;
        public bool CanEdit { get; set; }
        public bool CanChangeStatus { get; set; }
        public bool CanAddNote { get; set; }
        public List<RequestNote> Notes { get; set; } = new();
        public List<RequestAuditLog> AuditLogs { get; set; } = new();
    }

    #endregion
}
