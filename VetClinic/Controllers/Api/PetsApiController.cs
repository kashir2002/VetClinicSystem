using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace VetClinic.Controllers.Api
{
    [ApiController]
    [Route("api/pets")]
    [Authorize]
    public class PetsApiController : ControllerBase
    {
        private readonly IPetService _petService;
        private readonly UserManager<ApplicationUser> _userManager;

        public PetsApiController(IPetService petService, UserManager<ApplicationUser> userManager)
        {
            _petService = petService;
            _userManager = userManager;
        }

        // GET /api/pets/5/vaccines
        [HttpGet("{id:int}/vaccines")]
        public async Task<ActionResult<PetVaccinesDto>> GetVaccines(int id)
        {
            var isStaff = User.IsInRole("Admin") || User.IsInRole("Veterinarian");
            var schedule = await _petService.GetVaccineScheduleAsync(id, _userManager.GetUserId(User)!, isStaff);

            if (schedule == null)
                return NotFound(new { error = $"Pet {id} not found." });

            return Ok(schedule);
        }
    }
}