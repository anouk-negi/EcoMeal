using EcoMeal.Api.Dtos;

namespace EcoMeal.Api.Services.Interfaces
{
    public interface IProfileService
    {
        Task<ProfileGetDto?> GetProfileByIdAsync(Guid userId);
    }
}
