using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;

namespace VetClinic.Controllers.Api
{
    [ApiController]
    [Route("api/reports")]
    [Authorize(Roles = "Admin")]
    public class ReportsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ReportsApiController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET /api/reports/services
        // GET /api/reports/services?from=2026-12-01&to=2026-12-31
        [HttpGet("services")]
        public async Task<ActionResult<List<ServiceReportDto>>> ServiceSummary(
            [FromQuery] DateOnly? from, [FromQuery] DateOnly? to)
        {
            if (from != null && to != null && from > to)
                return BadRequest(new { error = "'from' must be before 'to'." });

            // Only appointments that really happen count towards revenue
            var query = _context.Appointments
                .Where(a => a.Status == AppointmentStatus.Approved || a.Status == AppointmentStatus.Completed);

            if (from != null)
            {
                var fromDate = from.Value.ToDateTime(TimeOnly.MinValue);
                query = query.Where(a => a.StartTime >= fromDate);
            }

            if (to != null)
            {
                var toDate = to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
                query = query.Where(a => a.StartTime < toDate);
            }

            var report = await query
    .GroupBy(a => new { a.ServiceId, a.Service!.Name })
    .OrderByDescending(g => g.Sum(a => a.Price))
    .Select(g => new ServiceReportDto(
        g.Key.ServiceId,
        g.Key.Name,
        g.Count(),
        g.Sum(a => a.Price)))
    .ToListAsync();

            return Ok(report);
        }
    }
}