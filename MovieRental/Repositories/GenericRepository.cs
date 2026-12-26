using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace MovieRental.Repositories
{
    public class GenericRepository<T> : IGenericRepository<T> where T : class
    {
        private readonly DbSet<T> _set;

        public GenericRepository(DbContext context)
        {
            _set = context.Set<T>();
        }

        public IQueryable<T> Query() => _set.AsNoTracking();

        public async Task<List<T>> GetAllAsync() => await Query().ToListAsync();

        public async Task<T?> GetByIdAsync(object id) => await _set.FindAsync(id);

        public async Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate)
            => await Query().Where(predicate).ToListAsync();

        public async Task AddAsync(T entity) => await _set.AddAsync(entity);

        public void Update(T entity) => _set.Update(entity);

        public void Remove(T entity) => _set.Remove(entity);
    }
}
