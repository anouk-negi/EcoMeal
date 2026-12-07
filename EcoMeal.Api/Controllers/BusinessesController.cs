using EcoMeal.Api.Dtos;
using EcoMeal.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace EcoMeal.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BusinessesController : ControllerBase
    {
        private readonly IBusinessService _businessService;

        public BusinessesController(IBusinessService businessService)
        {
            _businessService = businessService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllBusinesses(
            [FromQuery] string? search,
            [FromQuery] Guid? businessTypeId,
            [FromQuery] bool hasAvailablePackages = false)
        {
            try
            {
                var businesses = await _businessService.GetAllBusinesses(search, businessTypeId, hasAvailablePackages);
                return Ok(businesses);
            }
            catch (NullReferenceException)
            {
                return NotFound(ModelState);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpGet("types")]
        public async Task<ActionResult<IEnumerable<LookupDto>>> GetBusinessTypes()
        {
            return Ok(await _businessService.GetBusinessTypesAsync());
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<BusinessGetDto>> GetBusinessById(Guid id)
        {
            var business = await _businessService.GetBusinessByIdAsync(id);
            if (business is null)
                return NotFound();

            return Ok(business);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Business")]
        public async Task<ActionResult<BusinessGetDto>> AddBusiness([FromBody] BusinessPostDto business)
        {
            var ownerId = ResolveUserId();
            if (ownerId == Guid.Empty)
                return Unauthorized();

            try
            {
                var created = await _businessService.AddBusinessAsync(ownerId, business);
                return CreatedAtAction(nameof(GetBusinessById), new { id = created.ID }, created);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Business")]
        public async Task<ActionResult<BusinessGetDto>> UpdateBusiness(Guid id, [FromBody] BusinessPostDto business)
        {
            var userId = ResolveUserId();
            if (userId == Guid.Empty)
                return Unauthorized();

            try
            {
                var updated = await _businessService.UpdateBusinessAsync(id, userId, User.IsInRole("Admin"), business);
                return updated is null ? NotFound() : Ok(updated);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin,Business")]
        public async Task<IActionResult> DeleteBusiness(Guid id)
        {
            var userId = ResolveUserId();
            if (userId == Guid.Empty)
                return Unauthorized();

            try
            {
                var deleted = await _businessService.DeleteBusinessAsync(id, userId, User.IsInRole("Admin"));
                return deleted ? NoContent() : NotFound();
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid();
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
        }

        private Guid ResolveUserId()
        {
            var claimVal = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            return Guid.TryParse(claimVal, out var id) ? id : Guid.Empty;
        }
    }
}
