using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;

namespace VetClinic.Controllers.Api
{
    [ApiController]
    [Route("api/appointments")]
    [Authorize] // logged-in users (by default)
    public class AppointmentsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IAppointmentService _appointmentService;

        public AppointmentsApiController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IAppointmentService appointmentService)
        {
            _context = context;
            _userManager = userManager;
            _appointmentService = appointmentService;
        }

        private string CurrentUserId => _userManager.GetUserId(User)!;

        // GET /api/appointments/available-slots?serviceId=1&date=2026-12-02  (public)
        [HttpGet("available-slots")]
        [AllowAnonymous]
        public async Task<ActionResult<List<AvailableSlotDto>>> GetAvailableSlots(
            [FromQuery] int serviceId, [FromQuery] DateOnly date)
        {
            if (date < DateOnly.FromDateTime(DateTime.Today))
                return BadRequest(new { error = "Date must be today or later (format: yyyy-MM-dd)." });

            var slots = await _appointmentService.GetAvailableSlotsAsync(serviceId, date);
            if (slots == null)
                return NotFound(new { error = $"Service {serviceId} not found." });

            return Ok(slots);
        }

        // GET /api/appointments  (the current user's pets' appointments)
        [HttpGet]
        public async Task<ActionResult<List<AppointmentDto>>> GetMine()
        {
            var userId = CurrentUserId;
            var appointments = await WithDetails()
                .Where(a => a.Pet!.OwnerId == userId)
                .OrderByDescending(a => a.StartTime)
                .ToListAsync();

            return Ok(appointments.Select(ToDto).ToList());
        }

        // GET /api/appointments/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<AppointmentDto>> GetById(int id)
        {
            var userId = CurrentUserId;
            var appointment = await WithDetails()
                .FirstOrDefaultAsync(a => a.Id == id && a.Pet!.OwnerId == userId);

            if (appointment == null)
                return NotFound(new { error = $"Appointment {id} not found." });

            return Ok(ToDto(appointment));
        }

        // POST /api/appointments  (body: JSON)
        [HttpPost]
        public async Task<ActionResult<AppointmentDto>> Create(CreateAppointmentDto dto)
        {
            // Same business rules as the MVC page, from the service layer
            var result = await _appointmentService.BookAsync(
                CurrentUserId, dto.PetId!.Value, dto.ServiceId!.Value, dto.VeterinarianId!.Value, dto.Start!.Value);

            if (!result.Success)
                return BadRequest(new { error = result.Error });

            var created = await WithDetails().FirstAsync(a => a.Id == result.Appointment!.Id);

            // 201 Created + a Location header pointing to GET /api/appointments/{id}
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, ToDto(created));
        }

        // ---------- Helpers ----------

        private IQueryable<Appointment> WithDetails() =>
            _context.Appointments
                .Include(a => a.Pet)
                .Include(a => a.Service)
                .Include(a => a.Veterinarian);

        private static AppointmentDto ToDto(Appointment a) => new(
            a.Id,
            a.Pet!.Name,
            a.Service!.Name,
            a.Veterinarian!.FullName,
            a.StartTime,
            a.EndTime,
            a.Price,
            a.Status.ToString());
    }
}