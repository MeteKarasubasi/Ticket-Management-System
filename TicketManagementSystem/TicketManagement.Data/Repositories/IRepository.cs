using System.Linq.Expressions;

namespace TicketManagement.Data.Repositories
{
    /// <summary>
    /// Generic Repository Interface
    /// Tüm entity'ler için ortak CRUD işlemlerini tanımlar
    /// </summary>
    /// <typeparam name="T">Entity tipi</typeparam>
    public interface IRepository<T> where T : class
    {
        /// <summary>
        /// Tüm kayıtları getirir
        /// </summary>
        /// <returns>IQueryable entity koleksiyonu</returns>
        IQueryable<T> GetAll();

        /// <summary>
        /// ID'ye göre tek kayıt getirir
        /// </summary>
        /// <param name="id">Entity ID'si</param>
        /// <returns>Bulunan entity veya null</returns>
        Task<T?> GetByIdAsync(object id);

        /// <summary>
        /// ID'ye göre tek kayıt getirir (sync version)
        /// </summary>
        /// <param name="id">Entity ID'si</param>
        /// <returns>Bulunan entity veya null</returns>
        T? GetById(object id);

        /// <summary>
        /// Verilen koşula göre kayıtları getirir
        /// </summary>
        /// <param name="predicate">Filtreleme koşulu</param>
        /// <returns>IQueryable entity koleksiyonu</returns>
        IQueryable<T> GetWhere(Expression<Func<T, bool>> predicate);

        /// <summary>
        /// Verilen koşula göre ilk kaydı getirir
        /// </summary>
        /// <param name="predicate">Filtreleme koşulu</param>
        /// <returns>Bulunan entity veya null</returns>
        Task<T?> GetFirstOrDefaultAsync(Expression<Func<T, bool>> predicate);

        /// <summary>
        /// Verilen koşula göre tek kayıt getirir
        /// </summary>
        /// <param name="predicate">Filtreleme koşulu</param>
        /// <returns>Tek entity veya exception</returns>
        Task<T> GetSingleAsync(Expression<Func<T, bool>> predicate);

        /// <summary>
        /// Yeni kayıt ekler
        /// </summary>
        /// <param name="entity">Eklenecek entity</param>
        /// <returns>Eklenen entity</returns>
        Task<T> AddAsync(T entity);

        /// <summary>
        /// Yeni kayıt ekler (sync version)
        /// </summary>
        /// <param name="entity">Eklenecek entity</param>
        /// <returns>Eklenen entity</returns>
        T Add(T entity);

        /// <summary>
        /// Birden fazla kayıt ekler
        /// </summary>
        /// <param name="entities">Eklenecek entity listesi</param>
        /// <returns>Task</returns>
        Task AddRangeAsync(IEnumerable<T> entities);

        /// <summary>
        /// Kayıt günceller
        /// </summary>
        /// <param name="entity">Güncellenecek entity</param>
        /// <returns>Güncellenen entity</returns>
        T Update(T entity);

        /// <summary>
        /// Birden fazla kayıt günceller
        /// </summary>
        /// <param name="entities">Güncellenecek entity listesi</param>
        void UpdateRange(IEnumerable<T> entities);

        /// <summary>
        /// Kayıt siler
        /// </summary>
        /// <param name="entity">Silinecek entity</param>
        void Delete(T entity);

        /// <summary>
        /// ID'ye göre kayıt siler
        /// </summary>
        /// <param name="id">Silinecek entity ID'si</param>
        /// <returns>Task</returns>
        Task DeleteByIdAsync(object id);

        /// <summary>
        /// Birden fazla kayıt siler
        /// </summary>
        /// <param name="entities">Silinecek entity listesi</param>
        void DeleteRange(IEnumerable<T> entities);

        /// <summary>
        /// Verilen koşula göre kayıt var mı kontrol eder
        /// </summary>
        /// <param name="predicate">Kontrol koşulu</param>
        /// <returns>Kayıt var mı?</returns>
        Task<bool> AnyAsync(Expression<Func<T, bool>> predicate);

        /// <summary>
        /// Verilen koşula göre kayıt sayısını döndürür
        /// </summary>
        /// <param name="predicate">Sayma koşulu (opsiyonel)</param>
        /// <returns>Kayıt sayısı</returns>
        Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null);

        /// <summary>
        /// Navigation property'leri dahil ederek kayıtları getirir
        /// </summary>
        /// <param name="includes">Dahil edilecek property'ler</param>
        /// <returns>IQueryable entity koleksiyonu</returns>
        IQueryable<T> GetAllIncluding(params Expression<Func<T, object>>[] includes);

        /// <summary>
        /// Koşul ve navigation property'lerle kayıtları getirir
        /// </summary>
        /// <param name="predicate">Filtreleme koşulu</param>
        /// <param name="includes">Dahil edilecek property'ler</param>
        /// <returns>IQueryable entity koleksiyonu</returns>
        IQueryable<T> GetWhereIncluding(Expression<Func<T, bool>> predicate, params Expression<Func<T, object>>[] includes);
    }
}
