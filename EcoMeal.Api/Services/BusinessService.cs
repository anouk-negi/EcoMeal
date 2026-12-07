using EcoMeal.Api.Data.Entities;
using EcoMeal.Api.Dtos;
using EcoMeal.Api.Repository.Interfaces;
using EcoMeal.Api.Services.Interfaces;
using EcoMeal.Api.UnitOfWork;

namespace EcoMeal.Api.Services
{
    public class BusinessService : IBusinessService
    {
        private readonly IBusinessRepository _businessRepository;
        private readonly IBusinessTypeRepository _businessTypeRepository;
        private readonly IPackageRepository _packageRepository;
        private readonly IUnitOfWork _unitOfWork;

        public BusinessService(
            IBusinessRepository businessRepository,
            IBusinessTypeRepository businessTypeRepository,
            IPackageRepository packageRepository,
            IUnitOfWork unitOfWork)
        {
            _businessRepository = businessRepository;
            _businessTypeRepository = businessTypeRepository;
            _packageRepository = packageRepository;
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<BusinessGetDto>> GetAllBusinesses(
           string? search = null,
           Guid? businessTypeId = null,
           bool onlyWithAvailablePackages = false)
        {
            var businesses = await _businessRepository.GetAllAsync();

            if(businesses == null)
            {
                throw new NullReferenceException("No available businesses");
            }

            var types = (await _businessTypeRepository.GetAllAsync())
                .ToDictionary(t => t.ID, t => t.Name);

            var packagesByBusiness = (await _packageRepository.GetAllAsync())
                .GroupBy(p => p.BusinessID)
                .ToDictionary(g => g.Key, g => g.ToList());

            var now = DateTime.UtcNow;
            var term = search?.Trim();
            var result = new List<BusinessGetDto>();

            foreach (var b in businesses)
            {
                if (businessTypeId.HasValue && b.BusinessTypeID != businessTypeId.Value)
                    continue;

                var packages = packagesByBusiness.GetValueOrDefault(b.ID) ?? new List<Package>();
                var typeName = types.GetValueOrDefault(b.BusinessTypeID);
                var availableCount = packages.Count(p =>
                    (p.AvailableQuantity ?? 0) > 0 && p.PickupEnd >= now);

                if (onlyWithAvailablePackages && availableCount == 0)
                    continue;

                // Search matches the business itself, its type, or any of its packages
                if (!string.IsNullOrEmpty(term))
                {
                    var matches =
                        ContainsText(b.Name, term) ||
                        ContainsText(b.Description, term) ||
                        ContainsText(b.Address, term) ||
                        ContainsText(typeName, term) ||
                        packages.Any(p => ContainsText(p.Name, term) || ContainsText(p.Description, term));

                    if (!matches)
                        continue;
                }

                result.Add(new BusinessGetDto
                {
                    ID = b.ID,
                    Name = b.Name,
                    Description = b.Description,
                    Address = b.Address,
                    ImageURL = b.ImageURL,
                    BusinessTypeID = b.BusinessTypeID,
                    BusinessTypeName = typeName,
                    Latitude = b.Latitude,
                    Longitude = b.Longitude,
                    AvailablePackages = availableCount
                });
            }
            
            return result.OrderBy(b => b.Name).ToList();

        }

        public async Task<IEnumerable<LookupDto>> GetBusinessTypesAsync()
        {
            var types = await _businessTypeRepository.GetAllAsync();
            return types
                .Select(t => new LookupDto { ID = t.ID, Name = t.Name })
                .OrderBy(t => t.Name)
                .ToList();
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
                BusinessTypeName = businessType?.Name,
                Latitude = business.Latitude,
                Longitude = business.Longitude
            };
        }
        public async Task<BusinessGetDto> AddBusinessAsync(Guid ownerId, BusinessPostDto businessDto)
        {
            var type = await _businessTypeRepository.GetByIdAsync(businessDto.BusinessType)
                ?? throw new ArgumentException("Selected business type does not exist.");

            var business = new Business
            {
                ID = Guid.NewGuid(),
                OwnerID = ownerId,
                BusinessTypeID = type.ID,
                Name = businessDto.Name!.Trim(),
                Description = businessDto.Description?.Trim(),
                Address = businessDto.Address!.Trim(),
                ImageURL = string.IsNullOrWhiteSpace(businessDto.ImageURL) ? null : businessDto.ImageURL.Trim(),
                Latitude = businessDto.Latitude,
                Longitude = businessDto.Longitude
            };

            await _businessRepository.AddAsync(business);
            await _unitOfWork.Save();

            return new BusinessGetDto
            {
                ID = business.ID,
                Name = business.Name,
                Description = business.Description,
                Address = business.Address,
                ImageURL = business.ImageURL,
                BusinessTypeID = business.BusinessTypeID,
                BusinessTypeName = type.Name,
                Latitude = business.Latitude,
                Longitude = business.Longitude
            };
        }

        public async Task<BusinessGetDto?> UpdateBusinessAsync(
    Guid id, Guid userId, bool isAdmin, BusinessPostDto businessDto)
        {
            var business = await _businessRepository.GetByIdAsync(id);
            if (business is null)
                return null;

            EnsureCanManage(business, userId, isAdmin);

            var type = await _businessTypeRepository.GetByIdAsync(businessDto.BusinessType)
                ?? throw new ArgumentException("Selected business type does not exist.");

            business.BusinessTypeID = type.ID;
            business.Name = businessDto.Name!.Trim();
            business.Description = businessDto.Description?.Trim();
            business.Address = businessDto.Address!.Trim();
            business.ImageURL = string.IsNullOrWhiteSpace(businessDto.ImageURL) ? null : businessDto.ImageURL.Trim();
            business.Latitude = businessDto.Latitude;
            business.Longitude = businessDto.Longitude;

            // Entity is already tracked by the shared DbContext, so saving is enough.
            await _unitOfWork.Save();

            return new BusinessGetDto
            {
                ID = business.ID,
                Name = business.Name,
                Description = business.Description,
                Address = business.Address,
                ImageURL = business.ImageURL,
                BusinessTypeID = business.BusinessTypeID,
                BusinessTypeName = type.Name,
                Latitude = business.Latitude,
                Longitude = business.Longitude
            };
        }

        public async Task<bool> DeleteBusinessAsync(Guid id, Guid userId, bool isAdmin)
        {
            var business = await _businessRepository.GetByIdAsync(id);
            if (business is null)
                return false;

            EnsureCanManage(business, userId, isAdmin);

            var orders = (await _unitOfWork.OrderRepository.GetOrdersByBusinessIdAsync(id)).ToList();

            // Placed/past orders are history and aren't cascaded by the database, so refuse.
            var placedOrders = orders
                .Where(o => !string.Equals(o.Status?.Name, "Pending", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (placedOrders.Count > 0)
                throw new InvalidOperationException(
                    "This business has placed or past orders and cannot be deleted. " +
                    "Complete or cancel its orders first, or remove its packages instead.");

            // "Pending" orders are just customers' carts: remove them with the business.
            foreach (var cart in orders)
            {
                foreach (var line in cart.Packages.ToList())
                    await _unitOfWork.OrderPackageRepository.Delete(line);

                await _unitOfWork.OrderRepository.Delete(cart);
            }

            var packages = (await _packageRepository.GetAllAsync())
                .Where(p => p.BusinessID == id)
                .ToList();

            foreach (var package in packages)
                await _packageRepository.Delete(package);

            await _businessRepository.Delete(business);
            await _unitOfWork.Save();

            return true;
        }

        private static void EnsureCanManage(Business business, Guid userId, bool isAdmin)
        {
            if (!isAdmin && business.OwnerID != userId)
                throw new UnauthorizedAccessException("You can only manage your own businesses.");
        }

        private static bool ContainsText(string? source, string term) =>
           source != null && source.Contains(term, StringComparison.OrdinalIgnoreCase);
    }
}
