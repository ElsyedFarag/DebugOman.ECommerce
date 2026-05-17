using System.Linq.Expressions;

namespace DebugOman.Application.Interfaces
{
    public interface IRepository<T> where T : class
    {
        // ========================
        // Query
        // ========================

        IQueryable<T> Query();

        Task<IEnumerable<T>> GetAllAsync(
            Expression<Func<T, bool>>? predicate = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            Func<IQueryable<T>, IQueryable<T>>? include = null,
            bool asNoTracking = true,
            int? skip = null,
            int? take = null,
            CancellationToken cancellationToken = default);

        Task<T?> FirstOrDefaultAsync(
            Expression<Func<T, bool>> predicate,
            Func<IQueryable<T>, IQueryable<T>>? include = null,
            bool asNoTracking = true);

        Task<T?> GetByIdAsync(object id);

        Task<bool> ExistsAsync(Expression<Func<T, bool>>? predicate = null);

        Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null);
        Task<decimal> SumAsync(Expression<Func<T, decimal>> selector,
                                         Expression<Func<T, bool>>? predicate = null);
        // ========================
        // Pagination
        // ========================

        Task<(IEnumerable<T> Items, int TotalCount)> GetPagedAsync(
            int pageNumber,
            int pageSize,
            Expression<Func<T, bool>>? predicate = null,
            Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
            Func<IQueryable<T>, IQueryable<T>>? include = null,
            bool asNoTracking = true);
        IQueryable<T> Where(Expression<Func<T, bool>> predicate);
        // ========================
        // Commands
        // ========================

        Task AddAsync(T entity);
        Task AddRangeAsync(IEnumerable<T> entities);

        void Update(T entity);
        void UpdateRange(IEnumerable<T> entities); // ✅ الجديد

        void Delete(T entity);
        void DeleteRange(IEnumerable<T> entities);
    }
}