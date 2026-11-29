using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;

namespace VetClinic.Controllers.Api
{
    [ApiController]
    [Route("api/vets")]
    public class VetsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public VetsApiController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET /api/vets
        // GET /api/vets?specialty=surgery
        // GET /api/vets?serviceId=2
        [HttpGet]
        public async Task<ActionResult<List<VetDto>>> GetAll([FromQuery] string? specialty, [FromQuery] int? serviceId)
        {
            var query = _context.Veterinarians.AsQueryable();

            // Optional filters, added only when given
            if (!string.IsNullOrWhiteSpace(specialty))
            {
                query = query.Where(v => v.Specialties.Any(s => s.Name.Contains(specialty)));
            }

            if (serviceId != null)
            {
                query = query.Where(v => v.Services.Any(s => s.Id == serviceId));
            }

            var vets = await query
                .OrderBy(v => v.FullName)
                .Select(v => new VetDto(
                    v.Id,
                    v.FullName,
                    v.Phone,
                    v.Specialties.Select(s => s.Name).ToList(),
                    v.Services.Select(s => s.Name).ToList()))
                .ToListAsync();

            return Ok(vets);
        }

        // GET /api/vets/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<VetDto>> GetById(int id)
        {
            var vet = await _context.Veterinarians
                .Where(v => v.Id == id)
                .Select(v => new VetDto(
                    v.Id,
                    v.FullName,
                    v.Phone,
                    v.Specialties.Select(s => s.Name).ToList(),
                    v.Services.Select(s => s.Name).ToList()))
                .FirstOrDefaultAsync();

            if (vet == null) return NotFound(new { error = $"Veterinarian {id} not found." });
            return Ok(vet);
        }
    }
}