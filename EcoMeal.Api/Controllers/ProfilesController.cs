using EcoMeal.Api.Dtos;
using EcoMeal.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Security.Claims;

namespace EcoMeal.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ProfileController : ControllerBase
    {
        private readonly IProfileService _profileService;

        public ProfileController(IProfileService profileService)
        {
            _profileService = profileService;
        }

        [HttpGet]
        public async Task<ActionResult<ProfileGetDto>> GetProfile()
        {
            var resolvedUserId = ResolveUserId();
            if (resolvedUserId == Guid.Empty)
            {
                ModelState.AddModelError(nameof(resolvedUserId), "A valid UserID is required.");
                return ValidationProblem(ModelState);
            }

            var profile = await _profileService.GetProfileByIdAsync(resolvedUserId);
            return profile is null ? NotFound() : Ok(profile);
        }

        private Guid ResolveUserId()
        {
            var claimVal = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            return Guid.TryParse(claimVal, out var id) ? id : Guid.Empty;
        }
    }
}