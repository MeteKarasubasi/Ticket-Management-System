using TicketManagement.Models.Entities;

namespace TicketManagement.Business.Services
{
    /// <summary>
    /// RequestNote servisi interface'i
    /// Talep not ekleme, listeleme ve yönetim işlevlerini tanımlar
    /// </summary>
    public interface IRequestNoteService
    {
        /// <summary>
        /// Belirtilen talep için tüm notları getirir
        /// </summary>
        /// <param name="requestId">Talep ID'si</param>
        /// <returns>Not listesi</returns>
        Task<IEnumerable<RequestNote>> GetRequestNotesAsync(int requestId);

        /// <summary>
        /// Belirtilen talep için tüm notları getirir (Test compatibility için alias)
        /// </summary>
        /// <param name="requestId">Talep ID'si</param>
        /// <returns>Not listesi</returns>
        Task<IEnumerable<RequestNote>> GetNotesForRequestAsync(int requestId);

        /// <summary>
        /// Not ID'sine göre tek not getirir
        /// </summary>
        /// <param name="noteId">Not ID'si</param>
        /// <returns>RequestNote veya null</returns>
        Task<RequestNote?> GetNoteByIdAsync(int noteId);

        /// <summary>
        /// Yeni not ekler
        /// </summary>
        /// <param name="requestId">Talep ID'si</param>
        /// <param name="userId">Not ekleyen kullanıcı ID'si</param>
        /// <param name="noteText">Not içeriği</param>
        /// <param name="isPrivate">Özel not mu? (Sadece ekleyen ve atanan kişi görebilir)</param>
        /// <param name="notifyAssignedUser">Atanan kişiye bildirim gönderilsin mi?</param>
        /// <returns>Oluşturulan not</returns>
        Task<RequestNote> AddNoteAsync(int requestId, string userId, string noteText, bool isPrivate = false, bool notifyAssignedUser = true);

        /// <summary>
        /// Yeni not ekler (Test compatibility overload)
        /// </summary>
        /// <param name="requestId">Talep ID'si</param>
        /// <param name="userId">Not ekleyen kullanıcı ID'si</param>
        /// <param name="noteText">Not içeriği</param>
        /// <param name="noteType">Not türü</param>
        /// <param name="isPrivate">Özel not mu?</param>
        /// <returns>Oluşturulan not</returns>
        Task<RequestNote> AddNoteAsync(int requestId, string userId, string noteText, string noteType, bool isPrivate);

        /// <summary>
        /// Not günceller (sadece ekleyen kişi güncelleyebilir)
        /// </summary>
        /// <param name="noteId">Not ID'si</param>
        /// <param name="userId">Güncellemeyi yapan kullanıcı ID'si</param>
        /// <param name="newNoteText">Yeni not içeriği</param>
        /// <returns>Güncellenen not veya null (yetki yoksa)</returns>
        Task<RequestNote?> UpdateNoteAsync(int noteId, string userId, string newNoteText);

        /// <summary>
        /// Not günceller (Test compatibility overload)
        /// </summary>
        /// <param name="noteId">Not ID'si</param>
        /// <param name="newNoteText">Yeni not içeriği</param>
        /// <returns>İşlem başarılı mı?</returns>
        Task<bool> UpdateNoteAsync(int noteId, string newNoteText);

        /// <summary>
        /// Not siler (sadece ekleyen kişi veya admin silebilir)
        /// </summary>
        /// <param name="noteId">Not ID'si</param>
        /// <param name="userId">Silme işlemini yapan kullanıcı ID'si</param>
        /// <param name="isAdmin">Admin yetkisi var mı?</param>
        /// <returns>İşlem başarılı mı?</returns>
        Task<bool> DeleteNoteAsync(int noteId, string userId, bool isAdmin = false);

        /// <summary>
        /// Not siler (Test compatibility overload)
        /// </summary>
        /// <param name="noteId">Not ID'si</param>
        /// <returns>İşlem başarılı mı?</returns>
        Task<bool> DeleteNoteAsync(int noteId);

        /// <summary>
        /// Notu soft delete yapar (IsActive = false)
        /// </summary>
        /// <param name="noteId">Not ID'si</param>
        /// <returns>İşlem başarılı mı?</returns>
        Task<bool> SoftDeleteNoteAsync(int noteId);

        /// <summary>
        /// Soft delete edilmiş notu geri yükler (IsActive = true)
        /// </summary>
        /// <param name="noteId">Not ID'si</param>
        /// <returns>İşlem başarılı mı?</returns>
        Task<bool> RestoreNoteAsync(int noteId);

        /// <summary>
        /// Kullanıcının belirtilen talep için not ekleme yetkisi var mı?
        /// </summary>
        /// <param name="requestId">Talep ID'si</param>
        /// <param name="userId">Kullanıcı ID'si</param>
        /// <param name="userRole">Kullanıcı rolü</param>
        /// <returns>Yetki var mı?</returns>
        Task<bool> CanAddNoteAsync(int requestId, string userId, string userRole);

        /// <summary>
        /// Kullanıcının belirtilen talep için not ekleme yetkisi var mı? (Test compatibility overload)
        /// </summary>
        /// <param name="requestId">Talep ID'si</param>
        /// <param name="userId">Kullanıcı ID'si</param>
        /// <returns>Yetki var mı?</returns>
        Task<bool> CanAddNoteAsync(int requestId, string userId);

        /// <summary>
        /// Kullanıcının belirtilen notu görme yetkisi var mı?
        /// </summary>
        /// <param name="noteId">Not ID'si</param>
        /// <param name="userId">Kullanıcı ID'si</param>
        /// <param name="userRole">Kullanıcı rolü</param>
        /// <returns>Yetki var mı?</returns>
        Task<bool> CanViewNoteAsync(int noteId, string userId, string userRole);

        /// <summary>
        /// Son eklenen notları getirir (admin için dashboard)
        /// </summary>
        /// <param name="count">Kaç adet</param>
        /// <returns>Son notlar</returns>
        Task<IEnumerable<RequestNote>> GetRecentNotesAsync(int count = 10);

        /// <summary>
        /// Belirtilen kullanıcının eklediği notları getirir
        /// </summary>
        /// <param name="userId">Kullanıcı ID'si</param>
        /// <param name="pageNumber">Sayfa numarası</param>
        /// <param name="pageSize">Sayfa boyutu</param>
        /// <returns>Kullanıcının notları</returns>
        Task<IEnumerable<RequestNote>> GetUserNotesAsync(string userId, int pageNumber = 1, int pageSize = 20);

        /// <summary>
        /// Belirtilen tarih aralığında eklenen notları getirir
        /// </summary>
        /// <param name="startDate">Başlangıç tarihi</param>
        /// <param name="endDate">Bitiş tarihi</param>
        /// <param name="requestId">Opsiyonel: Belirli bir talep için</param>
        /// <returns>Tarih aralığındaki notlar</returns>
        Task<IEnumerable<RequestNote>> GetNotesByDateRangeAsync(DateTime startDate, DateTime endDate, int? requestId = null);
    }
}
