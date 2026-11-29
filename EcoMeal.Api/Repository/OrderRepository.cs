using EcoMeal.Api.Data;
using EcoMeal.Api.Data.Entities;
using EcoMeal.Api.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EcoMeal.Api.Repository
{
    public class OrderRepository : GenericRepository<Order>, IOrderRepository
    {
        public OrderRepository(EcoMealDbContext context)
            : base(context)
        {
        }

        public async Task<IEnumerable<Order>> GetOrdersByUserIdAsync(Guid userId)
        {
            return await _context.Orders
                .Include(o => o.Business)
                .Include(o => o.Status)
                .Include(o => o.Packages)
                    .ThenInclude(op => op.Package)
                .Where(o => o.UserID == userId)
                .ToListAsync();
        }

        public async Task<Order?> GetOrderWithDetailsByIdAsync(Guid orderId)
        {
            return await _context.Orders
                .Include(o => o.Business)
                .Include(o => o.Status)
                .Include(o => o.Packages)
                    .ThenInclude(op => op.Package)
                .FirstOrDefaultAsync(o => o.ID == orderId);
        }

        public async Task<Order?> GetPendingOrderByUserAndBusinessAsync(
            Guid userId,
            Guid businessId,
            Guid? pendingStatusId)
        {
            return await _context.Orders
                .Include(o => o.Packages)
                .FirstOrDefaultAsync(o =>
                    o.UserID == userId &&
                    o.BusinessID == businessId &&
                    (!pendingStatusId.HasValue || o.StatusID == pendingStatusId.Value));
        }
    }
}
