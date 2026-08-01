using TicketManagement.Data.Repositories;
using TicketManagement.Models.Entities;

namespace TicketManagement.Data.UnitOfWork
{
    /// <summary>
    /// Unit of Work Interface
    /// Birden fazla repository'nin tek transaction içinde yönetimini sağlar
    /// </summary>
    public interface IUnitOfWork : IDisposable
    {
        /// <summary>
        /// Request repository'si
        /// </summary>
        IRepository<Request> RequestRepository { get; }

        /// <summary>
        /// RequestNote repository'si
        /// </summary>
        IRepository<RequestNote> RequestNoteRepository { get; }

        /// <summary>
        /// Notification repository'si
        /// </summary>
        IRepository<Notification> NotificationRepository { get; }

        /// <summary>
        /// User repository'si
        /// </summary>
        IRepository<User> UserRepository { get; }

        /// <summary>
        /// RequestAuditLog repository'si
        /// </summary>
        IRepository<RequestAuditLog> RequestAuditLogRepository { get; }

        /// <summary>
        /// Generic repository oluşturucu
        /// Diğer entity'ler için gerekirse kullanılır
        /// </summary>
        /// <typeparam name="T">Entity tipi</typeparam>
        /// <returns>Generic repository</returns>
        IRepository<T> Repository<T>() where T : class;

        /// <summary>
        /// Değişiklikleri veritabanına kaydet
        /// </summary>
        /// <returns>Etkilenen kayıt sayısı</returns>
        Task<int> SaveChangesAsync();

        /// <summary>
        /// Değişiklikleri veritabanına kaydet (alias for SaveChangesAsync)
        /// </summary>
        /// <returns>Etkilenen kayıt sayısı</returns>
        Task<int> CommitAsync();

        /// <summary>
        /// Senkron olarak değişiklikleri kaydet
        /// </summary>
        /// <returns>Etkilenen kayıt sayısı</returns>
        int SaveChanges();

        /// <summary>
        /// Transaction başlat
        /// </summary>
        /// <returns>Transaction</returns>
        Task<Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction> BeginTransactionAsync();

        /// <summary>
        /// Transaction commit et
        /// </summary>
        /// <param name="transaction">Commit edilecek transaction</param>
        /// <returns>Task</returns>
        Task CommitTransactionAsync(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction);

        /// <summary>
        /// Transaction rollback yap
        /// </summary>
        /// <param name="transaction">Rollback yapılacak transaction</param>
        /// <returns>Task</returns>
        Task RollbackTransactionAsync(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction);

        /// <summary>
        /// Veritabanına bağlantı durumunu kontrol et
        /// </summary>
        /// <returns>Bağlantı aktif mi?</returns>
        Task<bool> CanConnectAsync();

        /// <summary>
        /// Pending migration'ları uygula
        /// </summary>
        /// <returns>Task</returns>
        Task MigrateDatabaseAsync();

        /// <summary>
        /// Veritabanı oluşturulmuş mu kontrol et
        /// </summary>
        /// <returns>Veritabanı var mı?</returns>
        Task<bool> EnsureCreatedAsync();
    }
}
