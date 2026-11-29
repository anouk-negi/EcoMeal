using EcoMeal.Api.Data;
using EcoMeal.Api.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EcoMeal.Api.Repository
{
    public class GenericRepository<T> : IGenericRepository<T> where T : class
    {
        protected readonly EcoMealDbContext _context;
        private DbSet<T> _dbSet;

        public GenericRepository(EcoMealDbContext context)
        {
            _context = context;
            _dbSet = context.Set<T>();
        }

        public async Task<IEnumerable<T>> GetAllAsync()
        {
            return await _dbSet.ToListAsync();
        }

        public async Task<T?> GetByIdAsync(Guid id)
        {
            return await _dbSet.FindAsync(id);
        }

        public async Task AddAsync(T Entity)
        {
            await _dbSet.AddAsync(Entity);
        }

        public async Task Update(T Entity)
        {

            _dbSet.Update(Entity);
        }

        public async Task Delete(T entity)
        {
            if(entity != null)
            {
                _dbSet.Remove(entity);
            }
        }

        public async Task SaveAsync()
        {
            await _context.SaveChangesAsync();
        }
    }
}
