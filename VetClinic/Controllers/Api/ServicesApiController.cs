using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;

namespace VetClinic.Controllers.Api
{
    [ApiController]
    [Route("api/services")]
    public class ServicesApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ServicesApiController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET /api/services
        [HttpGet]
        public async Task<ActionResult<List<ServiceDto>>> GetAll()
        {
            var services = await _context.Services
                .OrderBy(s => s.Name)
                .Select(s => new ServiceDto(s.Id, s.Name, s.DurationMinutes, s.Price))
                .ToListAsync();

            return Ok(services);
        }
    }
}