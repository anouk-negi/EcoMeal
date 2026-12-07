using EcoMeal.Api.Data.Entities;
using EcoMeal.Api.Dtos;
using EcoMeal.Api.Services.Interfaces;
using EcoMeal.Api.UnitOfWork;

namespace EcoMeal.Api.Services
{
    public class ProfileService : IProfileService
    {
        private readonly IUnitOfWork _unitOfWork;

        public ProfileService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<ProfileGetDto?> GetProfileByIdAsync(Guid userId)
        {
            if (userId == Guid.Empty)
                return null;

            var user = await _unitOfWork.UserRepository.GetByIdAsync(userId);
            if (user is null)
                return null;

            var customerOrders = await _unitOfWork.OrderRepository.GetPlacedOrdersByUserIdAsync(userId);

            var allBusinesses = await _unitOfWork.BusinessRepository.GetAllAsync();
            var ownedBusinesses = allBusinesses.Where(b => b.OwnerID == userId).ToList();

            var businessProfiles = new List<BusinessProfileDto>();
            foreach (var business in ownedBusinesses)
            {
                var incoming = await _unitOfWork.OrderRepository.GetBusinessIncomingOrdersAsync(business.ID);
                var past = await _unitOfWork.OrderRepository.GetBusinessPastOrdersAsync(business.ID);

                businessProfiles.Add(new BusinessProfileDto
                {
                    ID = business.ID,
                    Name = business.Name,
                    Description = business.Description,
                    Address = business.Address,
                    ImageURL = business.ImageURL,
                    PendingOrders = incoming.Select(MapToOrderGetDto).ToList(),
                    PastOrders = past.Select(MapToOrderGetDto).ToList()
                });
            }

            var role = await _unitOfWork.RoleRepository.GetByIdAsync(user.RoleID);

            return new ProfileGetDto
            {
                UserID = user.Id,
                Name = user.Name,
                Email = user.Email,
                RoleName = role?.Name ?? (businessProfiles.Count > 0 ? "Business" : "Customer"),
                CustomerPastOrders = customerOrders.Select(MapToOrderGetDto).ToList(),
                Businesses = businessProfiles
            };
        }

        private static OrderGetDto MapToOrderGetDto(Order order)
        {
            return new OrderGetDto
            {
                ID = order.ID,
                UserID = order.UserID,
                CustomerName = order.User?.Name,
                CustomerEmail = order.User?.Email,
                BusinessID = order.BusinessID,
                BusinessName = order.Business?.Name,
                BusinessAddress = order.Business?.Address,
                StatusID = order.StatusID,
                StatusName = order.Status?.Name,
                Packages = order.Packages
                    .Select(MapToOrderPackageGetDto)
                    .ToList()
            };
        }

        private static OrderPackageGetDto MapToOrderPackageGetDto(OrderPackage orderPackage)
        {
            return new OrderPackageGetDto
            {
                OrderID = orderPackage.OrderID,
                PackageID = orderPackage.PackageID,
                PackageName = orderPackage.Package?.Name,
                ImageURL = orderPackage.Package?.ImageURL,
                UnitPrice = Convert.ToDouble(orderPackage.Package?.Price ?? 0),
                Quantity = orderPackage.Quantity,
                AvailableStock = orderPackage.Package?.AvailableQuantity ?? 0
            };
        }
    }
}