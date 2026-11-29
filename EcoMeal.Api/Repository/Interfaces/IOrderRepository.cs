using EcoMeal.Api.Data.Entities;

namespace EcoMeal.Api.Repository.Interfaces
{
    public interface IOrderRepository : IGenericRepository<Order>
    {
        Task<IEnumerable<Order>> GetOrdersByUserIdAsync(Guid userId);
        Task<Order?> GetOrderWithDetailsByIdAsync(Guid orderId);
        Task<Order?> GetPendingOrderByUserAndBusinessAsync(Guid userId, Guid businessId, Guid? placedStatusId = null);
    }
}
