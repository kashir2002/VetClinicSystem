using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetClinic.Data;

namespace VetClinic.Mcp
{
    [McpServerToolType]
    public class VetClinicTools
    {
        private readonly ApplicationDbContext _context;
        private readonly IAppointmentService _appointmentService;
        private readonly IPetService _petService;

        public VetClinicTools(
            ApplicationDbContext context,
            IAppointmentService appointmentService,
            IPetService petService)
        {
            _context = context;
            _appointmentService = appointmentService;
            _petService = petService;
        }

        // ---------- Tool 1: list services (helps the AI find ids) ----------
        [McpServerTool(Name = "hizmetler")]
        [Description("Lists the clinic's services with their id, duration and price. Use the id in the other tools.")]
        public async Task<string> Hizmetler()
        {
            var services = await _context.Services.OrderBy(s => s.Name).ToListAsync();

            var sb = new StringBuilder("Services:\n");
            foreach (var s in services)
            {
                sb.AppendLine($"- id {s.Id}: {s.Name} ({s.DurationMinutes} min, {s.Price:0.00} TL)");
            }
            return sb.ToString();
        }

        // ---------- Tool 2: free slots ----------
        [McpServerTool(Name = "uygun_saatler")]
        [Description("Lists which veterinarians are free, and at what times, for a service on a given day.")]
        public async Task<string> UygunSaatler(
            [Description("Service id (see the hizmetler tool).")] int hizmetId,
            [Description("Date in yyyy-MM-dd format, for example 2026-12-02.")] string tarih)
        {
            if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                return "Invalid date. Please use the yyyy-MM-dd format, for example 2026-12-02.";

            if (date < DateOnly.FromDateTime(DateTime.Today))
                return "The date cannot be in the past.";

            // Same method the REST API uses
            var slots = await _appointmentService.GetAvailableSlotsAsync(hizmetId, date);
            if (slots == null)
                return $"Service {hizmetId} was not found. Use the hizmetler tool to see the service ids.";

            if (slots.Count == 0)
                return $"There are no free slots for this service on {date:dd.MM.yyyy} ({date.DayOfWeek}).";

            var sb = new StringBuilder($"Free slots on {date:dd.MM.yyyy} ({date.DayOfWeek}):\n");
            foreach (var vetGroup in slots.GroupBy(s => new { s.VeterinarianId, s.VeterinarianName }))
            {
                var times = string.Join(", ", vetGroup.Select(s => s.Start.ToString("HH:mm")));
                sb.AppendLine($"- {vetGroup.Key.VeterinarianName} (veterinerId {vetGroup.Key.VeterinarianId}): {times}");
            }
            return sb.ToString();
        }

        // ---------- Tool 3: vaccine schedule (only the user's own pets) ----------
        [McpServerTool(Name = "asi_takvimi")]
        [Description("Returns the past, upcoming and overdue vaccinations of one of the user's pets, looked up by the pet's name.")]
        public async Task<string> AsiTakvimi(
            ClaimsPrincipal? user,
            [Description("The pet's name, for example Pamuk.")] string hayvanAdi)
        {
            var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return "You are not authenticated.";

            var isStaff = user!.IsInRole("Admin") || user.IsInRole("Veterinarian");
            var schedules = await _petService.GetVaccineSchedulesByNameAsync(hayvanAdi, userId, isStaff);

            if (schedules.Count == 0)
                return $"No pet named '{hayvanAdi}' was found among your pets.";

            var sb = new StringBuilder();
            foreach (var pet in schedules)
            {
                sb.AppendLine($"{pet.PetName} ({pet.Species})");

                sb.AppendLine(pet.Upcoming.Count == 0 ? "  Upcoming: none" : "  Upcoming:");
                foreach (var v in pet.Upcoming)
                    sb.AppendLine($"  - {v.VaccineName}: next dose {v.NextDoseDate:dd.MM.yyyy} ({v.Status})");

                if (pet.Overdue.Count > 0)
                {
                    sb.AppendLine("  Overdue:");
                    foreach (var v in pet.Overdue)
                        sb.AppendLine($"  - {v.VaccineName}: was due {v.NextDoseDate:dd.MM.yyyy}");
                }

                sb.AppendLine(pet.History.Count == 0 ? "  History: none" : "  History:");
                foreach (var v in pet.History)
                    sb.AppendLine($"  - {v.VaccineName}: given {v.DateGiven:dd.MM.yyyy}");
            }
            return sb.ToString();
        }

        // ---------- Tool 4: create an appointment (WRITES data) ----------
        [McpServerTool(Name = "randevu_olustur")]
        [Description("Creates an appointment request with status Pending for one of the user's pets. If the time is not possible, it explains why.")]
        public async Task<string> RandevuOlustur(
            ClaimsPrincipal? user,
            [Description("The pet's name, for example Pamuk.")] string hayvanAdi,
            [Description("Service id (see the hizmetler tool).")] int hizmetId,
            [Description("Veterinarian id (see the uygun_saatler tool).")] int veterinerId,
            [Description("Date in yyyy-MM-dd format, for example 2026-12-02.")] string tarih,
            [Description("Start time in HH:mm format, for example 14:00.")] string saat)
        {
            var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return "You are not authenticated.";

            if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                return "Invalid date. Please use the yyyy-MM-dd format.";

            if (!TimeOnly.TryParseExact(saat, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
                return "Invalid time. Please use the HH:mm format, for example 14:00.";

            // Only the user's own pets can be booked
            var name = hayvanAdi.Trim();
            var pet = await _context.Pets.FirstOrDefaultAsync(p => p.OwnerId == userId && p.Name == name);
            if (pet == null)
                return $"You don't have a pet named '{hayvanAdi}'.";

            // Exactly the same booking rules as the website and the REST API
            var result = await _appointmentService.BookAsync(userId, pet.Id, hizmetId, veterinerId, date.ToDateTime(time));

            if (!result.Success)
                return $"The appointment could not be created: {result.Error}";

            var a = result.Appointment!;
            return $"Appointment request created (id {a.Id}) for {pet.Name} on {a.StartTime:dd.MM.yyyy HH:mm}–{a.EndTime:HH:mm}. " +
                   $"Price: {a.Price:0.00} TL. Status: Pending (the clinic will confirm it).";
        }
    }
}