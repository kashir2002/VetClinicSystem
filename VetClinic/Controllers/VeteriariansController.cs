using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;

namespace VetClinic.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinariansController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public VeterinariansController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Veterinarians  (everyone can see the vets)
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var vets = await _context.Veterinarians
                .Include(v => v.Specialties)
                .Include(v => v.Services)
                .Include(v => v.User)
                .OrderBy(v => v.FullName)
                .ToListAsync();

            return View(vets);
        }

        // GET: /Veterinarians/Details/5
        [AllowAnonymous]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var vet = await _context.Veterinarians
                .Include(v => v.Specialties)
                .Include(v => v.Services)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null) return NotFound();
            return View(vet);
        }

        // GET: /Veterinarians/Create
        public async Task<IActionResult> Create()
        {
            var vm = new VeterinarianFormViewModel();
            await FillOptionsAsync(vm);
            return View(vm);
        }

        // POST: /Veterinarians/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VeterinarianFormViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                await FillOptionsAsync(vm);
                return View(vm);
            }

            var vet = new Veterinarian
            {
                FullName = vm.FullName,
                Phone = vm.Phone,
                Specialties = await _context.Specialties
                    .Where(s => vm.SelectedSpecialtyIds.Contains(s.Id))
                    .ToListAsync(),
                Services = await _context.Services
                    .Where(s => vm.SelectedServiceIds.Contains(s.Id))
                    .ToListAsync()
            };

            _context.Veterinarians.Add(vet);
            await _context.SaveChangesAsync();

            TempData["Message"] = $"{vet.FullName} was added.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Veterinarians/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var vet = await _context.Veterinarians
                .Include(v => v.Specialties)
                .Include(v => v.Services)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null) return NotFound();

            var vm = new VeterinarianFormViewModel
            {
                Id = vet.Id,
                FullName = vet.FullName,
                Phone = vet.Phone,
                SelectedSpecialtyIds = vet.Specialties.Select(s => s.Id).ToList(),
                SelectedServiceIds = vet.Services.Select(s => s.Id).ToList()
            };

            await FillOptionsAsync(vm);
            return View(vm);
        }

        // POST: /Veterinarians/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, VeterinarianFormViewModel vm)
        {
            if (id != vm.Id) return NotFound();

            if (!ModelState.IsValid)
            {
                await FillOptionsAsync(vm);
                return View(vm);
            }

            var vet = await _context.Veterinarians
                .Include(v => v.Specialties)
                .Include(v => v.Services)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (vet == null) return NotFound();

            vet.FullName = vm.FullName;
            vet.Phone = vm.Phone;

            vet.Specialties.Clear();
            vet.Specialties.AddRange(await _context.Specialties
                .Where(s => vm.SelectedSpecialtyIds.Contains(s.Id))
                .ToListAsync());

            vet.Services.Clear();
            vet.Services.AddRange(await _context.Services
                .Where(s => vm.SelectedServiceIds.Contains(s.Id))
                .ToListAsync());

            await _context.SaveChangesAsync();

            TempData["Message"] = $"{vet.FullName} was updated.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Veterinarians/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var vet = await _context.Veterinarians.FirstOrDefaultAsync(v => v.Id == id);
            if (vet == null) return NotFound();

            // Tell the view whether this vet still has appointments
            ViewData["AppointmentCount"] = await _context.Appointments.CountAsync(a => a.VeterinarianId == id);
            return View(vet);
        }

        // POST: /Veterinarians/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var vet = await _context.Veterinarians.FindAsync(id);
            if (vet == null) return RedirectToAction(nameof(Index));

            // Never delete history: a vet with appointments stays
            if (await _context.Appointments.AnyAsync(a => a.VeterinarianId == id))
            {
                TempData["Message"] = $"{vet.FullName} cannot be deleted because they have appointments.";
                return RedirectToAction(nameof(Index));
            }

            _context.Veterinarians.Remove(vet);
            await _context.SaveChangesAsync();

            TempData["Message"] = $"{vet.FullName} was deleted.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Veterinarians/CreateLogin/5
        public async Task<IActionResult> CreateLogin(int id)
        {
            var vet = await _context.Veterinarians.FindAsync(id);
            if (vet == null) return NotFound();

            if (vet.UserId != null)
            {
                TempData["Message"] = $"{vet.FullName} already has a login.";
                return RedirectToAction(nameof(Index));
            }

            return View(new VetLoginViewModel { VeterinarianId = vet.Id, VetName = vet.FullName });
        }

        // POST: /Veterinarians/CreateLogin
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateLogin(VetLoginViewModel vm)
        {
            var vet = await _context.Veterinarians.FindAsync(vm.VeterinarianId);
            if (vet == null) return NotFound();
            if (vet.UserId != null) return RedirectToAction(nameof(Index));

            vm.VetName = vet.FullName;
            if (!ModelState.IsValid) return View(vm);

            if (await _userManager.FindByEmailAsync(vm.Email) != null)
            {
                ModelState.AddModelError(nameof(vm.Email), "This email is already in use.");
                return View(vm);
            }

            // 1. Create the login account
            var user = new ApplicationUser
            {
                UserName = vm.Email,
                Email = vm.Email,
                EmailConfirmed = true,
                FullName = vet.FullName
            };

            var result = await _userManager.CreateAsync(user, vm.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
                return View(vm);
            }

            // 2. Give it the Veterinarian role
            await _userManager.AddToRoleAsync(user, "Veterinarian");

            // 3. Link the vet to the account
            vet.UserId = user.Id;
            await _context.SaveChangesAsync();

            TempData["Message"] = $"Login created for {vet.FullName}: {vm.Email}";
            return RedirectToAction(nameof(Index));
        }

        // Loads all specialties and services for the checkboxes
        private async Task FillOptionsAsync(VeterinarianFormViewModel vm)
        {
            vm.AllSpecialties = await _context.Specialties.OrderBy(s => s.Name).ToListAsync();
            vm.AllServices = await _context.Services.OrderBy(s => s.Name).ToListAsync();
        }
    }
}