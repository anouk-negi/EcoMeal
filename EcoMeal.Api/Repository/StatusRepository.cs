using EcoMeal.Api.Data;
using EcoMeal.Api.Data.Entities;
using EcoMeal.Api.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EcoMeal.Api.Repository
{
    public class StatusRepository : GenericRepository<Status>, IStatusRepository
    {
        public StatusRepository(EcoMealDbContext context)
            : base(context)
        {
        }

        public async Task<Status?> GetByNameAsync(string name)
        {
            return await _context.Status
                .FirstOrDefaultAsync(s => s.Name != null && s.Name.ToLower() == name.ToLower());
        }
    }
}
