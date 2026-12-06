using EcoMeal.Api.Dtos;
using EcoMeal.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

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
        public async Task<IActionResult> AddBusinessAsync([FromBody] BusinessPostDto business)
        {
            await _businessService.AddBusinessAsync(business);
            return Ok();
        }
    }
}
