using EcoMeal.Api.Dtos;
using EcoMeal.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace EcoMeal.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PackagesController : ControllerBase
    {
        private readonly IPackageService _packageService;

        public PackagesController(IPackageService packageService)
        {
            _packageService = packageService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<PackageGetDto>>> GetAll(
            [FromQuery] Guid? businessId,
            [FromQuery] Guid? packageTypeId,
            [FromQuery] bool onlyAvailable = false,
            [FromQuery] string? search = null,
            [FromQuery] float? maxPrice = null)
        {
            var items = await _packageService.GetAllAsync(businessId, packageTypeId, onlyAvailable, search, maxPrice);
            return Ok(items);
        }

        [HttpGet("types")]
        public async Task<ActionResult<IEnumerable<LookupDto>>> GetPackageTypes()
        {
            return Ok(await _packageService.GetPackageTypesAsync());
        }


        [HttpGet("{id}")]
        public async Task<ActionResult<PackageGetDto>> GetById(Guid id)
        {
            var item = await _packageService.GetByIdAsync(id);
            if (item is null)
                return NotFound();

            return Ok(item);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Business")]
        public async Task<ActionResult<PackageGetDto>> Create([FromBody] PackagePostDto dto)
        {
            var userId = ResolveUserId();
            if (userId == Guid.Empty)
                return Unauthorized();

            try
            {
                var created = await _packageService.CreateAsync(userId, User.IsInRole("Admin"), dto);
                return CreatedAtAction(nameof(GetById), new { id = created.ID }, created);
            }
            catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
            catch (KeyNotFoundException ex) { return NotFound(new { message = ex.Message }); }
            catch (UnauthorizedAccessException) { return Forbid(); }
        }

        private Guid ResolveUserId()
        {
            var claimVal = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            return Guid.TryParse(claimVal, out var id) ? id : Guid.Empty;
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin,Business")]
        public async Task<IActionResult> Update(Guid id, [FromBody] PackagePostDto dto)
        {
            try
            {
                var updated = await _packageService.UpdateAsync(id, dto);
                return updated ? NoContent() : NotFound();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin,Business")]
        public async Task<IActionResult> Delete(Guid id)
        {
            var deleted = await _packageService.DeleteAsync(id);
            return deleted ? NoContent() : NotFound();
        }
    }
}