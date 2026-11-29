using EcoMeal.Api.Data.Entities;

namespace EcoMeal.Api.Repository.Interfaces
{
    public interface IStatusRepository : IGenericRepository<Status>
    {
        Task<Status?> GetByNameAsync(string name);
    }
}
