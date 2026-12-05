using EcoMeal.Api.Data.Entities;
using EcoMeal.Api.Dtos;
using EcoMeal.Api.Services.Interfaces;
using EcoMeal.Api.UnitOfWork;

namespace EcoMeal.Api.Services
{
    public class OrderService : IOrderService
    {
        private readonly IUnitOfWork _unitOfWork;

        public OrderService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<IEnumerable<OrderGetDto>> GetOrdersByUserAsync(Guid userId)
        {
            var orders = await _unitOfWork.OrderRepository.GetCartOrdersByUserIdAsync(userId);
            return orders.Select(MapToOrderGetDto).ToList();
        }

        public async Task<OrderGetDto?> GetOrderByIdAsync(Guid orderId)
        {
            var order = await _unitOfWork.OrderRepository.GetOrderWithDetailsByIdAsync(orderId);
            return order is null ? null : MapToOrderGetDto(order);
        }

        public async Task<OrderGetDto> AddPackageToCartAsync(Guid authenticatedUserId, AddPackageToOrderDto dto)
        {

            if (authenticatedUserId == Guid.Empty)
                throw new ArgumentException("A valid UserID is required.");

            if (dto.Quantity <= 0)
                throw new ArgumentException("Quantity must be at least 1.");

            var package = await _unitOfWork.PackageRepository.GetByIdAsync(dto.PackageID);

            if(package == null)
            {
                throw new KeyNotFoundException($"Package '{dto.PackageID}' was not found.");
            }

            var pendingStatus = await _unitOfWork.StatusRepository.GetByNameAsync("Pending")
                ?? throw new InvalidOperationException("'Pending' status is not configured in the database.");

            Order? targetOrder = null;

            //identifying corresponding order
            if (dto.OrderID.HasValue && dto.OrderID.Value != Guid.Empty)
            {
                targetOrder = await _unitOfWork.OrderRepository.GetOrderWithDetailsByIdAsync(dto.OrderID.Value);

                if(targetOrder == null)
                {
                    throw new KeyNotFoundException($"Order '{dto.OrderID.Value}' was not found.");
                }

                if (targetOrder.UserID != authenticatedUserId)
                    throw new ArgumentException("This order does not belong to the current user.");

                if (targetOrder.BusinessID != package.BusinessID)
                    throw new ArgumentException("An order can only contain packages from one business.");

                if (targetOrder.StatusID != pendingStatus.ID)
                    throw new InvalidOperationException("Packages can only be added to a pending order.");
            }
            else
            {
                targetOrder = await _unitOfWork.OrderRepository
                    .GetPendingOrderByUserAndBusinessAsync(authenticatedUserId, package.BusinessID, pendingStatus.ID);
            }

            if (targetOrder == null)
            {
                targetOrder = new Order
                {
                    ID = Guid.NewGuid(),
                    UserID = authenticatedUserId,
                    BusinessID = package.BusinessID,
                    StatusID = pendingStatus.ID
                };

                await _unitOfWork.OrderRepository.AddAsync(targetOrder);
            }

            //incrementing package quantity
            var existingLine = await _unitOfWork.OrderPackageRepository
                .GetByOrderAndPackageAsync(targetOrder.ID, package.ID);

            var desiredTotalForPackage = (existingLine?.Quantity ?? 0) + dto.Quantity;
            var availableStock = package.AvailableQuantity ?? 0;
            if (availableStock < desiredTotalForPackage)
                throw new InvalidOperationException($"Only {availableStock} available for '{package.Name}'.");

            if (existingLine != null)
            {
                existingLine.Quantity += dto.Quantity;
                _unitOfWork.OrderPackageRepository.Update(existingLine);
            }
            else
            {
                var newLine = new OrderPackage
                {
                    OrderID = targetOrder.ID,
                    PackageID = package.ID,
                    Quantity = dto.Quantity
                };
                await _unitOfWork.OrderPackageRepository.AddAsync(newLine);
            }

            await _unitOfWork.Save();

            var savedOrder = await _unitOfWork.OrderRepository.GetOrderWithDetailsByIdAsync(targetOrder.ID);
            return MapToOrderGetDto(savedOrder!);
        }

        public async Task<OrderGetDto?> PlaceOrderAsync(Guid orderId, Guid userId)
        {
            var order = await _unitOfWork.OrderRepository.GetOrderWithDetailsByIdAsync(orderId);
            if (order is null)
                return null;

            if (order.UserID != userId)
                throw new UnauthorizedAccessException("This order does not belong to the current user.");

            var pendingStatus = await _unitOfWork.StatusRepository.GetByNameAsync("Pending")
                ?? throw new InvalidOperationException("'Pending' status is not configured in the database.");
            var placedStatus = await _unitOfWork.StatusRepository.GetByNameAsync("Placed")
                ?? throw new InvalidOperationException("'Placed' status is not configured in the database.");

            if (order.StatusID != pendingStatus.ID)
                throw new InvalidOperationException("Only pending orders can be placed.");

            if (order.Packages.Count == 0)
                throw new InvalidOperationException("Cannot place an empty order.");

            // Verify stock for all items before mutating any package
            var packagesById = new Dictionary<Guid, Package>();
            foreach (var item in order.Packages)
            {
                var package = item.Package ?? await _unitOfWork.PackageRepository.GetByIdAsync(item.PackageID)
                    ?? throw new KeyNotFoundException($"Package '{item.PackageID}' was not found.");

                var availableStock = package.AvailableQuantity ?? 0;
                if (availableStock < item.Quantity)
                    throw new InvalidOperationException(
                        $"Insufficient stock for '{package.Name}'. Requested: {item.Quantity}, Available: {availableStock}.");
                
                packagesById[item.PackageID] = package;
            }

            // Decrement stock only now that the order is being placed
            foreach (var item in order.Packages)
            {
                var package = packagesById[item.PackageID];
                package.AvailableQuantity = (package.AvailableQuantity ?? 0) - item.Quantity;
                _unitOfWork.PackageRepository.Update(package);
            }

            order.StatusID = placedStatus.ID;
            _unitOfWork.OrderRepository.Update(order);

            await _unitOfWork.Save();

            var refreshed = await _unitOfWork.OrderRepository.GetOrderWithDetailsByIdAsync(orderId);
            return refreshed is null ? null : MapToOrderGetDto(refreshed);
        }

        public async Task<OrderGetDto?> UpdatePackageQuantityAsync(Guid userId, UpdateOrderPackageQuantityDto dto)
        {
            var order = await _unitOfWork.OrderRepository.GetOrderWithDetailsByIdAsync(dto.OrderID);
            if (order is null)
                throw new ArgumentException("No valid order ID was provided.");

            if (order.UserID != userId)
                throw new UnauthorizedAccessException("This order does not belong to the current user.");

            if (!string.Equals(order.Status?.Name, "Pending", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Only pending orders can be edited.");

            var lineItem = await _unitOfWork.OrderPackageRepository
                .GetByOrderAndPackageAsync(dto.OrderID, dto.PackageID);

            if (lineItem is null)
                throw new ArgumentException($"No package with ID {dto.PackageID} in order {dto.OrderID}");


            if (dto.Quantity <= 0)
            {
                _unitOfWork.OrderPackageRepository.Delete(lineItem);

                var remainingCount = order.Packages.Count(op => op.PackageID != dto.PackageID);
                if (remainingCount == 0)
                {
                    var remaining = order.Packages.Count(op => op.PackageID != dto.PackageID);
                    if (remaining == 0)
                    {
                        _unitOfWork.OrderRepository.Delete(order);
                        await _unitOfWork.Save();
                        return null;  
                    }
                }
            }
            else
            {
                var package = await _unitOfWork.PackageRepository.GetByIdAsync(dto.PackageID)
                    ?? throw new KeyNotFoundException($"Package '{dto.PackageID}' was not found.");

                if ((package.AvailableQuantity ?? 0) < dto.Quantity)
                    throw new InvalidOperationException(
                        $"Only {package.AvailableQuantity ?? 0} available for '{package.Name}'.");

                lineItem.Quantity = dto.Quantity;
                _unitOfWork.OrderPackageRepository.Update(lineItem);
            }

            await _unitOfWork.Save();

            var refreshed = await _unitOfWork.OrderRepository.GetOrderWithDetailsByIdAsync(dto.OrderID);
            return refreshed is null ? null : MapToOrderGetDto(refreshed);
        }

        public async Task<bool> CancelOrderAsync(Guid userId, Guid orderId)
        {
            var order = await _unitOfWork.OrderRepository.GetOrderWithDetailsByIdAsync(orderId);
            if (order is null)
                return false;

            if (order.UserID != userId)
                throw new UnauthorizedAccessException("This order does not belong to the current user.");

            if (IsStatus(order, "Pending"))
            {
                foreach (var line in order.Packages.ToList())
                    _unitOfWork.OrderPackageRepository.Delete(line);
                _unitOfWork.OrderRepository.Delete(order);
            }
            else if (IsStatus(order, "Placed", "Confirmed"))
            {
                var cancelledStatus = await _unitOfWork.StatusRepository.GetByNameAsync("Cancelled")
                    ?? throw new InvalidOperationException("'Cancelled' status is not configured in the database.");

                foreach (var line in order.Packages)
                {
                    var package = line.Package ?? await _unitOfWork.PackageRepository.GetByIdAsync(line.PackageID);
                    if (package != null)
                    {
                        package.AvailableQuantity = (package.AvailableQuantity ?? 0) + line.Quantity;
                        _unitOfWork.PackageRepository.Update(package);
                    }
                }

                order.StatusID = cancelledStatus.ID;
                _unitOfWork.OrderRepository.Update(order);
            }
            else
            {
                throw new InvalidOperationException("This order can no longer be cancelled.");
            }

            await _unitOfWork.Save();
            return true;
        }

        private static bool IsStatus(Order order, params string[] names) =>
    names.Any(n => string.Equals(order.Status?.Name, n, StringComparison.OrdinalIgnoreCase));

        public async Task<OrderGetDto?> CompleteOrderAsync(Guid userId, Guid orderId)
        {
            var order = await _unitOfWork.OrderRepository.GetOrderWithDetailsByIdAsync(orderId);
            if (order is null)
                return null;

            if (order.Business?.OwnerID != userId)
                throw new UnauthorizedAccessException("Only the business that owns this order can complete it.");

            var currentStatus = order.Status?.Name;
            if (!string.Equals(currentStatus, "Placed", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(currentStatus, "Confirmed", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Only placed orders can be marked as completed.");
            }

            var completedStatus = await _unitOfWork.StatusRepository.GetByNameAsync("Completed")
                ?? await _unitOfWork.StatusRepository.GetByNameAsync("PickedUp")
                ?? throw new InvalidOperationException("Completed status is not configured in the database.");

            order.StatusID = completedStatus.ID;
            _unitOfWork.OrderRepository.Update(order);
            await _unitOfWork.Save();

            var refreshed = await _unitOfWork.OrderRepository.GetOrderWithDetailsByIdAsync(orderId);
            return refreshed is null ? null : MapToOrderGetDto(refreshed);
        }

        private static OrderGetDto MapToOrderGetDto(Order order)
        {
            return new OrderGetDto
            {
                ID = order.ID,
                UserID = order.UserID,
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
                ImageURL = orderPackage.Package?.ImageURL,
                PackageName = orderPackage.Package?.Name,
                UnitPrice = Convert.ToDouble(orderPackage.Package?.Price ?? 0),
                Quantity = orderPackage.Quantity,
                AvailableStock = orderPackage.Package?.AvailableQuantity ?? 0
            };
        }

    }
}
