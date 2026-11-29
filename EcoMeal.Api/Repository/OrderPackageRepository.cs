using EcoMeal.Api.Data;
using EcoMeal.Api.Data.Entities;
using EcoMeal.Api.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EcoMeal.Api.Repository
{
    public class OrderPackageRepository : GenericRepository<OrderPackage>, IOrderPackageRepository
    {
        public OrderPackageRepository(EcoMealDbContext context)
            : base(context)
        {
        }

        public async Task<OrderPackage?> GetByOrderAndPackageAsync(Guid orderId, Guid packageId)
        {
            return await _context.OrderPackages
                .FirstOrDefaultAsync(op => op.OrderID == orderId && op.PackageID == packageId);
        }

        public async Task<IEnumerable<OrderPackage>> GetByOrderIdAsync(Guid orderId)
        {
            return await _context.OrderPackages
                .Where(op => op.OrderID == orderId)
                .ToListAsync();
        }
    }
}
