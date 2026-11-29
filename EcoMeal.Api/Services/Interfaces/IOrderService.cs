using EcoMeal.Api.Dtos;

namespace EcoMeal.Api.Services.Interfaces
{
    public interface IOrderService
    {
        Task<IEnumerable<OrderGetDto>> GetOrdersByUserAsync(Guid userId);
        Task<OrderGetDto?> GetOrderByIdAsync(Guid orderId);
        Task<OrderGetDto> AddPackageToCartAsync(Guid authenticatedUserId, AddPackageToOrderDto dto);
        Task<OrderGetDto?> UpdatePackageQuantityAsync(UpdateOrderPackageQuantityDto dto);
        Task<bool> CancelOrderAsync(Guid orderId);
    }
}
