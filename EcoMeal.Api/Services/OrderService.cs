using EcoMeal.Api.Data.Entities;
using EcoMeal.Api.Dtos;
using EcoMeal.Api.Services.Interfaces;
using EcoMeal.Api.UnitOfWork;
using Microsoft.Identity.Client;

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
            var orders = await _unitOfWork.OrderRepository.GetOrdersByUserIdAsync(userId);
            return orders.Select(MapToOrderGetDto).ToList();
        }

        public async Task<OrderGetDto?> GetOrderByIdAsync(Guid orderId)
        {
            var order = await _unitOfWork.OrderRepository.GetOrderWithDetailsByIdAsync(orderId);
            return order is null ? null : MapToOrderGetDto(order);
        }

        public async Task<OrderGetDto> AddPackageToCartAsync(Guid authenticatedUserId, AddPackageToOrderDto dto)
        {
            var userId = dto.UserID.Value;

            if(!dto.UserID.HasValue || dto.UserID.Value == Guid.Empty)
            {
                userId = authenticatedUserId;
            }

            if (userId == Guid.Empty)
                throw new ArgumentException("A valid UserID is required.");

            if (dto.Quantity <= 0)
                throw new ArgumentException("Quantity must be at least 1.");

            var package = await _unitOfWork.PackageRepository.GetByIdAsync(dto.PackageID);

            if(package == null)
            {
                throw new KeyNotFoundException($"Package '{dto.PackageID}' was not found.");
            }

            var cancelledStatus = await _unitOfWork.StatusRepository.GetByNameAsync("Cancelled");
            var placedStatus = await _unitOfWork.StatusRepository.GetByNameAsync("Placed");

            Order? targetOrder = null;


            //identifying corresponding order
            if (dto.OrderID.HasValue && dto.OrderID.Value != Guid.Empty)
            {
                targetOrder = await _unitOfWork.OrderRepository.GetOrderWithDetailsByIdAsync(dto.OrderID.Value);

                if(targetOrder == null)
                {
                    throw new KeyNotFoundException($"Order '{dto.OrderID.Value}' was not found.");
                }

                if (targetOrder.UserID != userId)
                    throw new ArgumentException("This order does not belong to the current user.");

                if (targetOrder.BusinessID != package.BusinessID)
                    throw new ArgumentException("An order can only contain packages from one business.");

                if (cancelledStatus != null && targetOrder.StatusID == cancelledStatus.ID)
                    throw new InvalidOperationException("Cannot add packages to a cancelled order.");
            }
            else
            {
                targetOrder = await _unitOfWork.OrderRepository
                    .GetPendingOrderByUserAndBusinessAsync(userId, package.BusinessID, placedStatus?.ID);
            }

            if (targetOrder == null)
            {
                var pendingStatus = await _unitOfWork.StatusRepository.GetByNameAsync("Pending");

                if(pendingStatus == null)
                {
                    await _unitOfWork.StatusRepository.GetByNameAsync("Active");
                }

                targetOrder = new Order
                {
                    ID = Guid.NewGuid(),
                    UserID = userId,
                    BusinessID = package.BusinessID,
                    StatusID = pendingStatus?.ID ?? Guid.Empty
                };

                await _unitOfWork.OrderRepository.AddAsync(targetOrder);
            }

            //incrementing package quantity
            var existingLine = await _unitOfWork.OrderPackageRepository
                .GetByOrderAndPackageAsync(targetOrder.ID, package.ID);

            var desiredTotalForPackage = (existingLine?.Quantity ?? 0) + dto.Quantity;
            var availableStock = package.AvailableQuantitity ?? 0;
            if (availableStock < dto.Quantity)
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

        public async Task<OrderGetDto?> PlaceOrderAsync(Guid orderId)
        {
            var order = await _unitOfWork.OrderRepository.GetOrderWithDetailsByIdAsync(orderId);
            if (order is null)
                throw new ArgumentException("No valid order ID was provided.");

            if (order.Packages.Count == 0)
                throw new InvalidOperationException("Cannot place an empty order.");

            var placedStatus = await _unitOfWork.StatusRepository.GetByNameAsync("Placed");

            if (placedStatus != null && order.StatusID == placedStatus.ID)
                throw new InvalidOperationException("Order has already been placed.");

            // Verify stock for all items before mutating any package
            foreach (var item in order.Packages)
            {
                var package = item.Package ?? await _unitOfWork.PackageRepository.GetByIdAsync(item.PackageID)
                    ?? throw new KeyNotFoundException($"Package '{item.PackageID}' was not found.");

                var availableStock = package.AvailableQuantitity ?? 0;
                if (availableStock < item.Quantity)
                    throw new InvalidOperationException(
                        $"Insufficient stock for '{package.Name}'. Requested: {item.Quantity}, Available: {availableStock}.");
            }

            // Decrement stock only now that the order is being placed
            foreach (var item in order.Packages)
            {
                var package = item.Package ?? await _unitOfWork.PackageRepository.GetByIdAsync(item.PackageID)!;
                package.AvailableQuantitity = (package.AvailableQuantitity ?? 0) - item.Quantity;
                _unitOfWork.PackageRepository.Update(package);
            }

            if (placedStatus != null)
            {
                order.StatusID = placedStatus.ID;
                _unitOfWork.OrderRepository.Update(order);
            }

            await _unitOfWork.Save();

            var refreshed = await _unitOfWork.OrderRepository.GetOrderWithDetailsByIdAsync(orderId);
            return refreshed is null ? null : MapToOrderGetDto(refreshed);
        }

        public async Task<OrderGetDto?> UpdatePackageQuantityAsync(UpdateOrderPackageQuantityDto dto)
        {
            var order = await _unitOfWork.OrderRepository.GetOrderWithDetailsByIdAsync(dto.OrderID);
            if (order is null)
                throw new ArgumentException("No valid order ID was provided.");

            var lineItem = await _unitOfWork.OrderPackageRepository
                .GetByOrderAndPackageAsync(dto.OrderID, dto.PackageID);

            if (lineItem is null)
                throw new ArgumentException($"No package with ID {dto.PackageID} in order {dto.OrderID}");

            var package = await _unitOfWork.PackageRepository.GetByIdAsync(dto.PackageID);
            var currentQty = lineItem.Quantity;

            if (dto.Quantity <= 0)
            {
                if (package != null)
                {
                    package.AvailableQuantitity = (package.AvailableQuantitity ?? 0) + currentQty;
                    _unitOfWork.PackageRepository.Update(package);
                }

                _unitOfWork.OrderPackageRepository.Delete(lineItem);

                // If this was the last package in the order, cancel/remove the order
                var remainingCount = order.Packages.Count(op => op.PackageID != dto.PackageID);
                if (remainingCount == 0)
                {
                    var cancelledStatus = await _unitOfWork.StatusRepository.GetByNameAsync("Cancelled");
                    if (cancelledStatus != null)
                    {
                        order.StatusID = cancelledStatus.ID;
                        _unitOfWork.OrderRepository.Update(order);
                    }
                    else
                    {
                        _unitOfWork.OrderRepository.Delete(order);
                    }
                }
            }
            else
            {
                var delta = dto.Quantity - currentQty;
                if (delta > 0 && package != null)
                {
                    var availableStock = package.AvailableQuantitity ?? 0;
                    if (availableStock < delta)
                        throw new InvalidOperationException(
                            $"Only {availableStock} additional units available for '{package.Name}'.");

                    package.AvailableQuantitity = availableStock - delta;
                    _unitOfWork.PackageRepository.Update(package);
                }
                else if (delta < 0 && package != null)
                {
                    package.AvailableQuantitity = (package.AvailableQuantitity ?? 0) + Math.Abs(delta);
                    _unitOfWork.PackageRepository.Update(package);
                }

                lineItem.Quantity = dto.Quantity;
                _unitOfWork.OrderPackageRepository.Update(lineItem);
            }

            await _unitOfWork.Save();

            var refreshed = await _unitOfWork.OrderRepository.GetOrderWithDetailsByIdAsync(dto.OrderID);
            return refreshed is null ? null : MapToOrderGetDto(refreshed);
        }

        public async Task<bool> CancelOrderAsync(Guid orderId)
        {
            var order = await _unitOfWork.OrderRepository.GetOrderWithDetailsByIdAsync(orderId);
            if (order is null)
                return false;

            foreach (var item in order.Packages.ToList())
            {
                var package = item.Package ?? await _unitOfWork.PackageRepository.GetByIdAsync(item.PackageID);
                if (package != null)
                {
                    package.AvailableQuantitity = (package.AvailableQuantitity ?? 0) + item.Quantity;
                    _unitOfWork.PackageRepository.Update(package);
                }
                _unitOfWork.OrderPackageRepository.Delete(item);
            }

            var cancelledStatus = await _unitOfWork.StatusRepository.GetByNameAsync("Cancelled");
            if (cancelledStatus != null)
            {
                order.StatusID = cancelledStatus.ID;
                _unitOfWork.OrderRepository.Update(order);
            }
            else
            {
                _unitOfWork.OrderRepository.Delete(order);
            }

            await _unitOfWork.Save();
            return true;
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
                PackageName = orderPackage.Package?.Name,
                UnitPrice = Convert.ToDouble(orderPackage.Package?.Price ?? 0),
                Quantity = orderPackage.Quantity
            };
        }

    }
}
