using EcoMeal.Api.Data.Entities;
using EcoMeal.Api.Dtos;
using EcoMeal.Api.Services.Interfaces;
using EcoMeal.Api.UnitOfWork;

namespace EcoMeal.Api.Services
{
    public class PackageService : IPackageService
    {
        private readonly IUnitOfWork _unitOfWork;

        public PackageService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<PackageGetDto>> GetAllAsync(
            Guid? businessId = null,
            Guid? packageTypeId = null,
            bool onlyAvailable = false,
            string? search = null,
            float? maxPrice = null)
        {
            var packages = await _unitOfWork.PackageRepository.GetAllAsync();
            var businesses = (await _unitOfWork.BusinessRepository.GetAllAsync())
                .ToDictionary(b => b.ID, b => b.Name);
            var packageTypes = (await _unitOfWork.PackageTypeRepository.GetAllAsync())
                .ToDictionary(t => t.ID, t => t.Name);

            var query = packages.AsEnumerable();

            if (businessId.HasValue)
                query = query.Where(p => p.BusinessID == businessId.Value);

            if (packageTypeId.HasValue)
                query = query.Where(p => p.PackageTypeID == packageTypeId.Value);

            if (onlyAvailable)
                query = query.Where(p => (p.AvailableQuantity ?? 0) > 0 && p.PickupEnd >= DateTime.UtcNow);

            if (maxPrice.HasValue)
                query = query.Where(p => (p.Price ?? 0) <= maxPrice.Value);

            var term = search?.Trim();
            if (!string.IsNullOrEmpty(term))
            {
                query = query.Where(p =>
                    ContainsText(p.Name, term) ||
                    ContainsText(p.Description, term) ||
                    ContainsText(businesses.GetValueOrDefault(p.BusinessID), term) ||
                    ContainsText(packageTypes.GetValueOrDefault(p.PackageTypeID), term));
            }

            return query.Select(p => MapToGetDto(
                p,
                businesses.GetValueOrDefault(p.BusinessID),
                packageTypes.GetValueOrDefault(p.PackageTypeID))).ToList();
        }

        public async Task<IEnumerable<LookupDto>> GetPackageTypesAsync()
        {
            var types = await _unitOfWork.PackageTypeRepository.GetAllAsync();
            return types
                .Select(t => new LookupDto { ID = t.ID, Name = t.Name })
                .OrderBy(t => t.Name)
                .ToList();
        }


        public async Task<PackageGetDto?> GetByIdAsync(Guid id)
        {
            var package = await _unitOfWork.PackageRepository.GetByIdAsync(id);
            if (package is null)
                return null;

            var business = await _unitOfWork.BusinessRepository.GetByIdAsync(package.BusinessID);
            var packageType = await _unitOfWork.PackageTypeRepository.GetByIdAsync(package.PackageTypeID);

            return MapToGetDto(package, business?.Name, packageType?.Name);
        }

        public async Task<PackageGetDto> CreateAsync(PackagePostDto dto)
        {
            if (dto.PickupEnd <= dto.PickupStart)
                throw new ArgumentException("PickupEnd must be later than PickupStart.");

            var entity = new Package
            {
                ID = Guid.NewGuid(),
                BusinessID = dto.BusinessID,
                PackageTypeID = dto.PackageTypeID,
                Name = dto.Name,
                Description = dto.Description,
                Price = dto.Price,
                AvailableQuantity = dto.AvailableQuantity,
                PickupStart = dto.PickupStart,
                PickupEnd = dto.PickupEnd,
                ImageURL = dto.ImageURL
            };

            await _unitOfWork.PackageRepository.AddAsync(entity);
            await _unitOfWork.Save();

            var business = await _unitOfWork.BusinessRepository.GetByIdAsync(entity.BusinessID);
            var packageType = await _unitOfWork.PackageTypeRepository.GetByIdAsync(entity.PackageTypeID);

            return MapToGetDto(entity, business?.Name, packageType?.Name);
        }

        public async Task<bool> UpdateAsync(Guid id, PackagePostDto dto)
        {
            if (dto.PickupEnd <= dto.PickupStart)
                throw new ArgumentException("PickupEnd must be later than PickupStart.");

            var existing = await _unitOfWork.PackageRepository.GetByIdAsync(id);
            if (existing is null)
                return false;

            existing.BusinessID = dto.BusinessID;
            existing.PackageTypeID = dto.PackageTypeID;
            existing.Name = dto.Name;
            existing.Description = dto.Description;
            existing.Price = dto.Price;
            existing.AvailableQuantity = dto.AvailableQuantity;
            existing.PickupStart = dto.PickupStart;
            existing.PickupEnd = dto.PickupEnd;
            existing.ImageURL = dto.ImageURL;

            _unitOfWork.PackageRepository.Update(existing);
            await _unitOfWork.Save();
            return true;
        }

        public async Task<bool> DeleteAsync(Guid id)
        {
            var existing = await _unitOfWork.PackageRepository.GetByIdAsync(id);
            if (existing is null)
                return false;

            _unitOfWork.PackageRepository.Delete(existing);
            await _unitOfWork.Save();
            return true;
        }

        private static PackageGetDto MapToGetDto(
            Package p,
            string? businessName = null,
            string? packageTypeName = null) => new()
            {
                ID = p.ID,
                BusinessID = p.BusinessID,
                BusinessName = businessName ?? p.Business?.Name,
                PackageTypeID = p.PackageTypeID,
                PackageTypeName = packageTypeName ?? p.Type?.Name,
                Name = p.Name,
                Description = p.Description,
                Price = p.Price,
                AvailableQuantity = p.AvailableQuantity,
                PickupStart = p.PickupStart,
                PickupEnd = p.PickupEnd,
                ImageURL = p.ImageURL
            };

        public async Task<PackageGetDto> CreateAsync(Guid userId, bool isAdmin, PackagePostDto dto)
        {
            if (dto.PickupEnd <= dto.PickupStart)
                throw new ArgumentException("PickupEnd must be later than PickupStart.");

            if (dto.PickupEnd <= DateTime.UtcNow)
                throw new ArgumentException("PickupEnd must be in the future.");

            var business = await _unitOfWork.BusinessRepository.GetByIdAsync(dto.BusinessID)
                ?? throw new KeyNotFoundException("Business not found.");

            if (!isAdmin && business.OwnerID != userId)
                throw new UnauthorizedAccessException("You can only add packages to your own businesses.");

            var packageType = await _unitOfWork.PackageTypeRepository.GetByIdAsync(dto.PackageTypeID)
                ?? throw new ArgumentException("Selected package type does not exist.");

            var entity = new Package
            {
                ID = Guid.NewGuid(),
                BusinessID = business.ID,
                PackageTypeID = packageType.ID,
                Name = dto.Name,
                Description = dto.Description,
                Price = dto.Price,
                AvailableQuantity = dto.AvailableQuantity,
                PickupStart = dto.PickupStart,
                PickupEnd = dto.PickupEnd,
                ImageURL = string.IsNullOrWhiteSpace(dto.ImageURL) ? null : dto.ImageURL
            };

            await _unitOfWork.PackageRepository.AddAsync(entity);
            await _unitOfWork.Save();

            return MapToGetDto(entity, business.Name, packageType.Name);
        }


        private static bool ContainsText(string? source, string term) =>
            source != null && source.Contains(term, StringComparison.OrdinalIgnoreCase);
    }
}