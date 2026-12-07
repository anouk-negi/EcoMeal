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

        public async Task<IEnumerable<Order>> GetCartOrdersByUserIdAsync(Guid userId)
        {
            return await _context.Orders
                .Include(o => o.Business)
                .Include(o => o.Status)
                .Include(o => o.Packages)
                    .ThenInclude(op => op.Package)
                .Where(o => o.UserID == userId && o.Status != null && o.Status.Name == "Pending")
                .ToListAsync();
        }
        public async Task<IEnumerable<Order>> GetPlacedOrdersByUserIdAsync(Guid userId)
        {
            return await _context.Orders
                .Include(o => o.Business)
                .Include(o => o.Status)
                .Include(o => o.Packages)
                    .ThenInclude(op => op.Package)
                .Where(o => o.UserID == userId && (o.Status == null || o.Status.Name != "Pending"))
                .ToListAsync();
        }
        public async Task<IEnumerable<Order>> GetOrdersByBusinessIdAsync(Guid businessId)
        {
            return await _context.Orders
                .Include(o => o.Status)
                .Include(o => o.Packages)
                .Where(o => o.BusinessID == businessId)
                .ToListAsync();
        }


        public async Task<IEnumerable<Order>> GetBusinessIncomingOrdersAsync(Guid businessId)
        {
            return await _context.Orders
                .Include(o => o.User)
                .Include(o => o.Business)
                .Include(o => o.Status)
                .Include(o => o.Packages)
                    .ThenInclude(op => op.Package)
                .Where(o => o.BusinessID == businessId &&
                            o.Status != null &&
                            (o.Status.Name == "Placed" || o.Status.Name == "Confirmed"))
                .ToListAsync();
        }

        public async Task<IEnumerable<Order>> GetBusinessPastOrdersAsync(Guid businessId)
        {
            return await _context.Orders
                .Include(o => o.User)
                .Include(o => o.Business)
                .Include(o => o.Status)
                .Include(o => o.Packages)
                    .ThenInclude(op => op.Package)
                .Where(o => o.BusinessID == businessId &&
                            o.Status != null &&
                            (o.Status.Name == "Completed" || o.Status.Name == "PickedUp" || o.Status.Name == "Cancelled"))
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
