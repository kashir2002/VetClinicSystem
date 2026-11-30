using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;

namespace VetClinic.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ClinicHoursController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ClinicHoursController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /ClinicHours
        public async Task<IActionResult> Index()
        {
            var hours = await _context.ClinicHours
                .OrderBy(h => ((int)h.DayOfWeek + 6) % 7)   // Monday first, Sunday last
                .ToListAsync();

            return View(hours);
        }

        // POST: /ClinicHours  (all seven days at once)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(List<ClinicHour> hours)
        {
            if (!ModelState.IsValid) return View(hours);

            var existing = await _context.ClinicHours.ToListAsync();

            foreach (var input in hours)
            {
                var row = existing.FirstOrDefault(h => h.Id == input.Id);
                if (row == null) continue;

                row.IsOpen = input.IsOpen;
                row.OpenTime = input.IsOpen ? input.OpenTime : null;
                row.CloseTime = input.IsOpen ? input.CloseTime : null;
            }

            await _context.SaveChangesAsync();
            TempData["Message"] = "Clinic hours saved.";
            return RedirectToAction(nameof(Index));
        }
    }
}