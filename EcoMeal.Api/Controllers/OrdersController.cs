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

        [HttpGet("cart")]
        public async Task<ActionResult<IEnumerable<OrderGetDto>>> Get()
        {
            var resolvedUserId = ResolveUserId();
            if (resolvedUserId == Guid.Empty)
                return BadRequest(new { message = "User ID could not be resolved." });

            var orders = await _orderService.GetOrdersByUserAsync(resolvedUserId);
            return Ok(orders);
        }

        [HttpGet("{orderId:guid}")]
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
                var userId = ResolveUserId();
                if (userId == Guid.Empty) return Unauthorized();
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
            var userId = ResolveUserId();
            if (userId == Guid.Empty) return Unauthorized();

            try
            {
                var updated = await _orderService.UpdatePackageQuantityAsync(userId, dto);
                return updated is null ? NoContent() : Ok(updated);  
            }
            catch (UnauthorizedAccessException) { return Forbid(); }
            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
            catch (ArgumentException ex) { return NotFound(new { message = ex.Message }); }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
        }

        [HttpDelete("{orderId}")]
        public async Task<IActionResult> Cancel(Guid orderId)
        {
            var userId = ResolveUserId();
            if (userId == Guid.Empty) return Unauthorized();

            try
            {
                var cancelled = await _orderService.CancelOrderAsync(userId, orderId);
                return cancelled ? NoContent() : NotFound();
            }
            catch (UnauthorizedAccessException) { return Forbid(); }
            catch (ArgumentException ex) { return NotFound(new { message = ex.Message }); }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
        }

        [HttpPost("{orderId:guid}/complete")]
        public async Task<ActionResult<OrderGetDto>> CompleteOrder(Guid orderId)
        {
            if (orderId == Guid.Empty)
            {
                ModelState.AddModelError(nameof(orderId), "OrderID cannot be empty.");
                return ValidationProblem(ModelState);
            }

            try
            {
                var userId = ResolveUserId();
                var completed = await _orderService.CompleteOrderAsync(userId,orderId);
                return completed is null ? NotFound() : Ok(completed);
            }
            catch(UnauthorizedAccessException) { return Forbid(); }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return ValidationProblem(ModelState);
            }
        }

        [HttpPost("{orderId:guid}/place")]
        public async Task<ActionResult<OrderGetDto>> PlaceOrder(Guid orderId)
        {
            var userId = ResolveUserId();
            if (userId == Guid.Empty)
                return Unauthorized();

            try
            {
                var placed = await _orderService.PlaceOrderAsync(orderId, userId);
                return placed is null ? NotFound() : Ok(placed);
            }
            catch (UnauthorizedAccessException) { return Forbid(); }
            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
            catch (InvalidOperationException ex) { return BadRequest(new { message = ex.Message }); }
        }

        private Guid ResolveUserId()
        {
            var claimVal = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            return Guid.TryParse(claimVal, out var id) ? id : Guid.Empty;
        }
    }
}
