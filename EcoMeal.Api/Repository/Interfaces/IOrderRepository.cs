using EcoMeal.Api.Data.Entities;

namespace EcoMeal.Api.Repository.Interfaces
{
    public interface IOrderRepository : IGenericRepository<Order>
    {
        Task<IEnumerable<Order>> GetCartOrdersByUserIdAsync(Guid userId);
        Task<IEnumerable<Order>> GetPlacedOrdersByUserIdAsync(Guid userId);
        Task<IEnumerable<Order>> GetOrdersByBusinessIdAsync(Guid businessId);
        Task<IEnumerable<Order>> GetBusinessIncomingOrdersAsync(Guid businessId);
        Task<IEnumerable<Order>> GetBusinessPastOrdersAsync(Guid businessId);
        Task<Order?> GetOrderWithDetailsByIdAsync(Guid orderId);
        Task<Order?> GetPendingOrderByUserAndBusinessAsync(Guid userId, Guid businessId, Guid? placedStatusId = null);
    }
}
