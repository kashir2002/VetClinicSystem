using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;

namespace VetClinic.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Admin
        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);
            var monthStart = new DateTime(today.Year, today.Month, 1);
            var nextMonthStart = monthStart.AddMonths(1);

            var vm = new AdminDashboardViewModel
            {
                PendingCount = await _context.Appointments
                    .CountAsync(a => a.Status == AppointmentStatus.Pending),

                TodayCount = await _context.Appointments
                    .CountAsync(a => a.StartTime >= today && a.StartTime < tomorrow
                                  && (a.Status == AppointmentStatus.Approved || a.Status == AppointmentStatus.Completed)),

                MemberCount = (await _userManager.GetUsersInRoleAsync("Member")).Count,
                PetCount = await _context.Pets.CountAsync(),
                VetCount = await _context.Veterinarians.CountAsync(),
                ServiceCount = await _context.Services.CountAsync(),

                MonthRevenue = await _context.Appointments
                    .Where(a => a.StartTime >= monthStart && a.StartTime < nextMonthStart
                             && (a.Status == AppointmentStatus.Approved || a.Status == AppointmentStatus.Completed))
                    .SumAsync(a => (decimal?)a.Price) ?? 0,

                PendingAppointments = await _context.Appointments
                    .Include(a => a.Pet).ThenInclude(p => p!.Owner)
                    .Include(a => a.Service)
                    .Include(a => a.Veterinarian)
                    .Where(a => a.Status == AppointmentStatus.Pending)
                    .OrderBy(a => a.StartTime)
                    .Take(10)
                    .ToListAsync(),

                TodayAppointments = await _context.Appointments
                    .Include(a => a.Pet)
                    .Include(a => a.Service)
                    .Include(a => a.Veterinarian)
                    .Where(a => a.StartTime >= today && a.StartTime < tomorrow
                             && a.Status != AppointmentStatus.Rejected && a.Status != AppointmentStatus.Cancelled)
                    .OrderBy(a => a.StartTime)
                    .ToListAsync()
            };

            return View(vm);
        }
    }
}