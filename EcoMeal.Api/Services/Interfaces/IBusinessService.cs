using EcoMeal.Api.Data.Entities;
using EcoMeal.Api.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace EcoMeal.Api.Services.Interfaces
{
    public interface IBusinessService
    {
        Task<IEnumerable<BusinessGetDto>> GetAllBusinesses(
             string? search = null,
             Guid? businessTypeId = null,
             bool onlyWithAvailablePackages = false);
        Task<IEnumerable<LookupDto>> GetBusinessTypesAsync();
        Task<BusinessGetDto?> GetBusinessByIdAsync(Guid id);
        Task<BusinessGetDto> AddBusinessAsync(Guid ownerId, BusinessPostDto businessDto);
        Task<BusinessGetDto?> UpdateBusinessAsync(Guid id, Guid userId, bool isAdmin, BusinessPostDto businessDto);
        Task<bool> DeleteBusinessAsync(Guid id, Guid userId, bool isAdmin);
    }
}
