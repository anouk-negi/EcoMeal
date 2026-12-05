using EcoMeal.Api.Data.Entities;
using EcoMeal.Api.Dtos;
using EcoMeal.Api.Repository.Interfaces;
using EcoMeal.Api.Services.Interfaces;

namespace EcoMeal.Api.Services
{
    public class BusinessService : IBusinessService
    {
        private readonly IBusinessRepository _businessRepository;
        private readonly IBusinessTypeRepository _businessTypeRepository;

        public BusinessService(
    IBusinessRepository businessRepository,
    IBusinessTypeRepository businessTypeRepository)
        {
            _businessRepository = businessRepository;
            _businessTypeRepository = businessTypeRepository;
        }

        public async Task<IEnumerable<BusinessGetDto>> GetAllBusinesses()
        {
            var businesses = await _businessRepository.GetAllAsync();

            if(businesses == null)
            {
                throw new NullReferenceException("No available businesses");
            }

            var dtos = businesses
                .Select(b => new BusinessGetDto
                {
                    ID = b.ID,
                    Name = b.Name,
                    Description = b.Description,
                    Address = b.Address,
                    ImageURL = b.ImageURL,
                    BusinessTypeID = b.BusinessTypeID
                })
                .ToList();

            return dtos;
        }

        public async Task<BusinessGetDto?> GetBusinessByIdAsync(Guid id)
        {
            var business = await _businessRepository.GetByIdAsync(id);

            if (business == null)
            {
                return null;
            }

            var businessType = await _businessTypeRepository.GetByIdAsync(business.BusinessTypeID);

            return new BusinessGetDto
            {
                ID = business.ID,
                Name = business.Name,
                Description = business.Description,
                Address = business.Address,
                ImageURL = business.ImageURL,
                BusinessTypeID = business.BusinessTypeID,
                BusinessTypeName = businessType?.Name
            };
        }
        public async Task AddBusinessAsync(BusinessPostDto businessDto)
        {
            var business = new Business()
            {
                OwnerID = businessDto.OwnerID,
                Name = businessDto.Name,
                Description = businessDto.Description,
                Address = businessDto.Address,
                ImageURL = businessDto.ImageURL,
                BusinessTypeID = businessDto.BusinessType
            };

            await _businessRepository.AddAsync(business);
        }
    }
}
