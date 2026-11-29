using EcoMeal.Api.Data.Entities;

namespace EcoMeal.Api.Repository.Interfaces
{
    public interface IOrderPackageRepository : IGenericRepository<OrderPackage>
    {
        Task<OrderPackage?> GetByOrderAndPackageAsync(Guid orderId, Guid packageId);
        Task<IEnumerable<OrderPackage>> GetByOrderIdAsync(Guid orderId);
    }
}
