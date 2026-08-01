using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TicketManagement.Data.Context;
using TicketManagement.Data.Repositories;
using TicketManagement.Models.Entities;

namespace TicketManagement.Data.UnitOfWork
{
    /// <summary>
    /// Unit of Work Implementation
    /// Repository'lerin tek transaction içinde yönetimi
    /// </summary>
    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _context;
        private readonly Dictionary<Type, object> _repositories = new();
        private bool _disposed = false;

        // Lazy initialization için repository field'ları
        private IRepository<Request>? _requestRepository;
        private IRepository<RequestNote>? _requestNoteRepository;
        private IRepository<Notification>? _notificationRepository;
        private IRepository<User>? _userRepository;
        private IRepository<RequestAuditLog>? _requestAuditLogRepository;

        /// <summary>
        /// Constructor - DbContext dependency injection ile alınır
        /// </summary>
        /// <param name="context">Veritabanı bağlamı</param>
        public UnitOfWork(ApplicationDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <summary>
        /// Request repository'si - Lazy initialization
        /// </summary>
        public IRepository<Request> RequestRepository
        {
            get
            {
                _requestRepository ??= new Repository<Request>(_context);
                return _requestRepository;
            }
        }

        /// <summary>
        /// RequestNote repository'si - Lazy initialization
        /// </summary>
        public IRepository<RequestNote> RequestNoteRepository
        {
            get
            {
                _requestNoteRepository ??= new Repository<RequestNote>(_context);
                return _requestNoteRepository;
            }
        }

        /// <summary>
        /// Notification repository'si - Lazy initialization
        /// </summary>
        public IRepository<Notification> NotificationRepository
        {
            get
            {
                _notificationRepository ??= new Repository<Notification>(_context);
                return _notificationRepository;
            }
        }

        /// <summary>
        /// User repository'si - Lazy initialization
        /// </summary>
        public IRepository<User> UserRepository
        {
            get
            {
                _userRepository ??= new Repository<User>(_context);
                return _userRepository;
            }
        }

        /// <summary>
        /// RequestAuditLog repository'si - Lazy initialization
        /// </summary>
        public IRepository<RequestAuditLog> RequestAuditLogRepository
        {
            get
            {
                _requestAuditLogRepository ??= new Repository<RequestAuditLog>(_context);
                return _requestAuditLogRepository;
            }
        }

        /// <summary>
        /// Generic repository oluşturucu
        /// Diğer entity'ler için gerekirse kullanılır
        /// </summary>
        /// <typeparam name="T">Entity tipi</typeparam>
        /// <returns>Generic repository</returns>
        public IRepository<T> Repository<T>() where T : class
        {
            var type = typeof(T);

            if (!_repositories.ContainsKey(type))
            {
                _repositories[type] = new Repository<T>(_context);
            }

            return (IRepository<T>)_repositories[type];
        }

        /// <summary>
        /// Değişiklikleri veritabanına kaydet (Async)
        /// </summary>
        /// <returns>Etkilenen kayıt sayısı</returns>
        public async Task<int> SaveChangesAsync()
        {
            try
            {
                return await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException ex)
            {
                // Concurrency conflict handling
                throw new InvalidOperationException("Veri güncellenirken eşzamanlılık hatası oluştu. Lütfen sayfayı yenileyip tekrar deneyin.", ex);
            }
            catch (DbUpdateException ex)
            {
                // Database update error handling
                throw new InvalidOperationException("Veritabanı güncelleme hatası: " + ex.InnerException?.Message, ex);
            }
        }

        /// <summary>
        /// Senkron olarak değişiklikleri kaydet
        /// </summary>
        /// <returns>Etkilenen kayıt sayısı</returns>
        public int SaveChanges()
        {
            try
            {
                return _context.SaveChanges();
            }
            catch (DbUpdateConcurrencyException ex)
            {
                throw new InvalidOperationException("Veri güncellenirken eşzamanlılık hatası oluştu. Lütfen sayfayı yenileyip tekrar deneyin.", ex);
            }
            catch (DbUpdateException ex)
            {
                throw new InvalidOperationException("Veritabanı güncelleme hatası: " + ex.InnerException?.Message, ex);
            }
        }

        /// <summary>
        /// Değişiklikleri veritabanına kaydet (alias for SaveChangesAsync)
        /// </summary>
        /// <returns>Etkilenen kayıt sayısı</returns>
        public async Task<int> CommitAsync()
        {
            return await SaveChangesAsync();
        }

        /// <summary>
        /// Transaction başlat
        /// </summary>
        /// <returns>Transaction</returns>
        public async Task<IDbContextTransaction> BeginTransactionAsync()
        {
            return await _context.Database.BeginTransactionAsync();
        }

        /// <summary>
        /// Transaction commit et
        /// </summary>
        /// <param name="transaction">Commit edilecek transaction</param>
        /// <returns>Task</returns>
        public async Task CommitTransactionAsync(IDbContextTransaction transaction)
        {
            if (transaction == null)
                throw new ArgumentNullException(nameof(transaction));

            try
            {
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
            finally
            {
                await transaction.DisposeAsync();
            }
        }

        /// <summary>
        /// Transaction rollback yap
        /// </summary>
        /// <param name="transaction">Rollback yapılacak transaction</param>
        /// <returns>Task</returns>
        public async Task RollbackTransactionAsync(IDbContextTransaction transaction)
        {
            if (transaction == null)
                throw new ArgumentNullException(nameof(transaction));

            await transaction.RollbackAsync();
            await transaction.DisposeAsync();
        }

        /// <summary>
        /// Veritabanına bağlantı durumunu kontrol et
        /// </summary>
        /// <returns>Bağlantı aktif mi?</returns>
        public async Task<bool> CanConnectAsync()
        {
            try
            {
                return await _context.Database.CanConnectAsync();
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Pending migration'ları uygula
        /// </summary>
        /// <returns>Task</returns>
        public async Task MigrateDatabaseAsync()
        {
            try
            {
                await _context.Database.MigrateAsync();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Veritabanı migration işlemi başarısız: " + ex.Message, ex);
            }
        }

        /// <summary>
        /// Veritabanı oluşturulmuş mu kontrol et
        /// </summary>
        /// <returns>Veritabanı var mı?</returns>
        public async Task<bool> EnsureCreatedAsync()
        {
            return await _context.Database.EnsureCreatedAsync();
        }

        /// <summary>
        /// Dispose pattern implementation
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Protected dispose method
        /// </summary>
        /// <param name="disposing">Disposing managed resources?</param>
        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed && disposing)
            {
                _context?.Dispose();
                _repositories.Clear();
                _disposed = true;
            }
        }

        /// <summary>
        /// Destructor
        /// </summary>
        ~UnitOfWork()
        {
            Dispose(false);
        }
    }
}
