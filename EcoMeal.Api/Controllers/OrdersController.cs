using EcoMeal.Api.Dtos;
using EcoMeal.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace EcoMeal.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;

        public OrdersController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        [HttpGet("my")]
        public async Task<ActionResult<IEnumerable<OrderGetDto>>> GetMyOrders([FromQuery] Guid? userId = null)
        {
            var resolvedUserId = ResolveUserId(userId);
            if (resolvedUserId == Guid.Empty)
                return BadRequest(new { message = "User ID could not be resolved." });

            var orders = await _orderService.GetOrdersByUserAsync(resolvedUserId);
            return Ok(orders);
        }

        [HttpGet("{orderId}")]
        public async Task<ActionResult<OrderGetDto>> GetById(Guid orderId)
        {
            var order = await _orderService.GetOrderByIdAsync(orderId);
            return order is null ? NotFound() : Ok(order);
        }

        [HttpPost]
        public async Task<ActionResult<OrderGetDto>> AddPackage([FromBody] AddPackageToOrderDto dto)
        {
            try
            {
                var userId = ResolveUserId(dto.UserID);
                var order = await _orderService.AddPackageToCartAsync(userId, dto);
                return Ok(order);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPatch("package-quantity")]
        public async Task<ActionResult<OrderGetDto>> UpdatePackageQuantity([FromBody] UpdateOrderPackageQuantityDto dto)
        {
            try
            {
                var updated = await _orderService.UpdatePackageQuantityAsync(dto);
                return updated is null ? NotFound() : Ok(updated);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpDelete("{orderId}")]
        public async Task<IActionResult> Cancel(Guid orderId)
        {
            var cancelled = await _orderService.CancelOrderAsync(orderId);
            return cancelled ? NoContent() : NotFound();
        }

        private Guid ResolveUserId(Guid? explicitUserId)
        {
            if (explicitUserId.HasValue && explicitUserId.Value != Guid.Empty)
                return explicitUserId.Value;

            var claimVal = User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue("sub")
                ?? User.FindFirstValue("userId")
                ?? User.FindFirstValue("id");

            return Guid.TryParse(claimVal, out var parsed) ? parsed : Guid.Empty;
        }
    }
}
