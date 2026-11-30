using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;

namespace VetClinic.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /
        public async Task<IActionResult> Index()
        {
            var vm = new HomeViewModel
            {
                Services = await _context.Services
                    .OrderBy(s => s.Name)
                    .ToListAsync(),

                Vets = await _context.Veterinarians
                    .Include(v => v.Specialties)
                    .OrderBy(v => v.FullName)
                    .ToListAsync(),

                ClinicHours = await _context.ClinicHours
                    .OrderBy(h => ((int)h.DayOfWeek + 6) % 7)   // Monday first
                    .ToListAsync()
            };

            return View(vm);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult Contact()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}