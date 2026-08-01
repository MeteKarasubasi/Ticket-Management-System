using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using TicketManagement.Data.Context;

namespace TicketManagement.Data.Repositories
{
    /// <summary>
    /// Generic Repository Implementation
    /// IRepository interface'inin Entity Framework ile implementasyonu
    /// </summary>
    /// <typeparam name="T">Entity tipi</typeparam>
    public class Repository<T> : IRepository<T> where T : class
    {
        protected readonly ApplicationDbContext _context;
        protected readonly DbSet<T> _dbSet;

        /// <summary>
        /// Constructor - DbContext dependency injection ile alınır
        /// </summary>
        /// <param name="context">Veritabanı bağlamı</param>
        public Repository(ApplicationDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _dbSet = _context.Set<T>();
        }

        /// <summary>
        /// Tüm kayıtları getirir
        /// </summary>
        /// <returns>IQueryable entity koleksiyonu</returns>
        public virtual IQueryable<T> GetAll()
        {
            return _dbSet.AsNoTracking();
        }

        /// <summary>
        /// ID'ye göre tek kayıt getirir
        /// </summary>
        /// <param name="id">Entity ID'si</param>
        /// <returns>Bulunan entity veya null</returns>
        public virtual async Task<T?> GetByIdAsync(object id)
        {
            return await _dbSet.FindAsync(id);
        }

        /// <summary>
        /// ID'ye göre tek kayıt getirir (sync version)
        /// </summary>
        /// <param name="id">Entity ID'si</param>
        /// <returns>Bulunan entity veya null</returns>
        public virtual T? GetById(object id)
        {
            return _dbSet.Find(id);
        }

        /// <summary>
        /// Verilen koşula göre kayıtları getirir
        /// </summary>
        /// <param name="predicate">Filtreleme koşulu</param>
        /// <returns>IQueryable entity koleksiyonu</returns>
        public virtual IQueryable<T> GetWhere(Expression<Func<T, bool>> predicate)
        {
            return _dbSet.Where(predicate).AsNoTracking();
        }

        /// <summary>
        /// Verilen koşula göre ilk kaydı getirir
        /// </summary>
        /// <param name="predicate">Filtreleme koşulu</param>
        /// <returns>Bulunan entity veya null</returns>
        public virtual async Task<T?> GetFirstOrDefaultAsync(Expression<Func<T, bool>> predicate)
        {
            return await _dbSet.FirstOrDefaultAsync(predicate);
        }

        /// <summary>
        /// Verilen koşula göre tek kayıt getirir
        /// </summary>
        /// <param name="predicate">Filtreleme koşulu</param>
        /// <returns>Tek entity veya exception</returns>
        public virtual async Task<T> GetSingleAsync(Expression<Func<T, bool>> predicate)
        {
            return await _dbSet.SingleAsync(predicate);
        }

        /// <summary>
        /// Yeni kayıt ekler
        /// </summary>
        /// <param name="entity">Eklenecek entity</param>
        /// <returns>Eklenen entity</returns>
        public virtual async Task<T> AddAsync(T entity)
        {
            if (entity == null)
                throw new ArgumentNullException(nameof(entity));

            var entry = await _dbSet.AddAsync(entity);
            return entry.Entity;
        }

        /// <summary>
        /// Yeni kayıt ekler (sync version)
        /// </summary>
        /// <param name="entity">Eklenecek entity</param>
        /// <returns>Eklenen entity</returns>
        public virtual T Add(T entity)
        {
            if (entity == null)
                throw new ArgumentNullException(nameof(entity));

            var entry = _dbSet.Add(entity);
            return entry.Entity;
        }

        /// <summary>
        /// Birden fazla kayıt ekler
        /// </summary>
        /// <param name="entities">Eklenecek entity listesi</param>
        /// <returns>Task</returns>
        public virtual async Task AddRangeAsync(IEnumerable<T> entities)
        {
            if (entities == null || !entities.Any())
                return;

            await _dbSet.AddRangeAsync(entities);
        }

        /// <summary>
        /// Kayıt günceller
        /// </summary>
        /// <param name="entity">Güncellenecek entity</param>
        /// <returns>Güncellenen entity</returns>
        public virtual T Update(T entity)
        {
            if (entity == null)
                throw new ArgumentNullException(nameof(entity));

            _dbSet.Update(entity);
            return entity;
        }

        /// <summary>
        /// Birden fazla kayıt günceller
        /// </summary>
        /// <param name="entities">Güncellenecek entity listesi</param>
        public virtual void UpdateRange(IEnumerable<T> entities)
        {
            if (entities == null || !entities.Any())
                return;

            _dbSet.UpdateRange(entities);
        }

        /// <summary>
        /// Kayıt siler
        /// </summary>
        /// <param name="entity">Silinecek entity</param>
        public virtual void Delete(T entity)
        {
            if (entity == null)
                throw new ArgumentNullException(nameof(entity));

            if (_context.Entry(entity).State == EntityState.Detached)
            {
                _dbSet.Attach(entity);
            }

            _dbSet.Remove(entity);
        }

        /// <summary>
        /// ID'ye göre kayıt siler
        /// </summary>
        /// <param name="id">Silinecek entity ID'si</param>
        /// <returns>Task</returns>
        public virtual async Task DeleteByIdAsync(object id)
        {
            var entity = await GetByIdAsync(id);
            if (entity != null)
            {
                Delete(entity);
            }
        }

        /// <summary>
        /// Birden fazla kayıt siler
        /// </summary>
        /// <param name="entities">Silinecek entity listesi</param>
        public virtual void DeleteRange(IEnumerable<T> entities)
        {
            if (entities == null || !entities.Any())
                return;

            _dbSet.RemoveRange(entities);
        }

        /// <summary>
        /// Verilen koşula göre kayıt var mı kontrol eder
        /// </summary>
        /// <param name="predicate">Kontrol koşulu</param>
        /// <returns>Kayıt var mı?</returns>
        public virtual async Task<bool> AnyAsync(Expression<Func<T, bool>> predicate)
        {
            return await _dbSet.AnyAsync(predicate);
        }

        /// <summary>
        /// Verilen koşula göre kayıt sayısını döndürür
        /// </summary>
        /// <param name="predicate">Sayma koşulu (opsiyonel)</param>
        /// <returns>Kayıt sayısı</returns>
        public virtual async Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null)
        {
            return predicate == null
                ? await _dbSet.CountAsync()
                : await _dbSet.CountAsync(predicate);
        }

        /// <summary>
        /// Navigation property'leri dahil ederek kayıtları getirir
        /// </summary>
        /// <param name="includes">Dahil edilecek property'ler</param>
        /// <returns>IQueryable entity koleksiyonu</returns>
        public virtual IQueryable<T> GetAllIncluding(params Expression<Func<T, object>>[] includes)
        {
            IQueryable<T> query = _dbSet.AsNoTracking();

            foreach (var include in includes)
            {
                query = query.Include(include);
            }

            return query;
        }

        /// <summary>
        /// Koşul ve navigation property'lerle kayıtları getirir
        /// </summary>
        /// <param name="predicate">Filtreleme koşulu</param>
        /// <param name="includes">Dahil edilecek property'ler</param>
        /// <returns>IQueryable entity koleksiyonu</returns>
        public virtual IQueryable<T> GetWhereIncluding(Expression<Func<T, bool>> predicate, params Expression<Func<T, object>>[] includes)
        {
            IQueryable<T> query = _dbSet.Where(predicate).AsNoTracking();

            foreach (var include in includes)
            {
                query = query.Include(include);
            }

            return query;
        }
    }
}
