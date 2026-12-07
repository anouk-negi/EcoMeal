using EcoMeal.Api.Data.Entities;
using EcoMeal.Api.Dtos;

namespace EcoMeal.Api.Services.Interfaces
{
    public interface IOrderService
    {
        Task<IEnumerable<OrderGetDto>> GetOrdersByUserAsync(Guid userId);
        Task<OrderGetDto?> GetOrderByIdAsync(Guid orderId);
        Task<OrderGetDto> AddPackageToCartAsync(Guid authenticatedUserId, AddPackageToOrderDto dto);
        Task<OrderGetDto?> UpdatePackageQuantityAsync(Guid userId, UpdateOrderPackageQuantityDto dto);
        Task<bool> CancelOrderAsync(Guid userId, Guid orderId);
        Task<OrderGetDto?> CompleteOrderAsync(Guid userId, Guid orderId);
        Task<OrderGetDto?> PlaceOrderAsync(Guid orderId, Guid userId);
    }
}
