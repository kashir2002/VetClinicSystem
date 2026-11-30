using Microsoft.EntityFrameworkCore;
using VetClinic.Data;

namespace VetClinic.Business
{
    public interface IPetService
    {
        // Returns null if the pet doesn't exist or the user may not see it
        Task<PetVaccinesDto?> GetVaccineScheduleAsync(int petId, string userId, bool isStaff);
        // All of the user's pets with this name (staff: all pets with this name)
        Task<List<PetVaccinesDto>> GetVaccineSchedulesByNameAsync(string petName, string userId, bool isStaff);
    }

    public class PetService : IPetService
    {
        private readonly ApplicationDbContext _context;

        public PetService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<PetVaccinesDto?> GetVaccineScheduleAsync(int petId, string userId, bool isStaff)
        {
            // Owner rule: staff see every pet, members only their own
            var pet = await _context.Pets
                .Include(p => p.VaccineRecords)
                .FirstOrDefaultAsync(p => p.Id == petId && (isStaff || p.OwnerId == userId));

            if (pet == null) return null;

            var today = DateOnly.FromDateTime(DateTime.Today);

            var history = pet.VaccineRecords
                .OrderByDescending(v => v.DateGiven)
                .Select(v => ToDto(v, today))
                .ToList();

            var upcoming = pet.VaccineRecords
                .Where(v => v.NextDoseDate != null && v.NextDoseDate >= today)
                .OrderBy(v => v.NextDoseDate)
                .Select(v => ToDto(v, today))
                .ToList();

            var overdue = pet.VaccineRecords
                .Where(v => v.NextDoseDate != null && v.NextDoseDate < today)
                .OrderBy(v => v.NextDoseDate)
                .Select(v => ToDto(v, today))
                .ToList();

            return new PetVaccinesDto(pet.Id, pet.Name, pet.Species, history, upcoming, overdue);
        }

        public async Task<List<PetVaccinesDto>> GetVaccineSchedulesByNameAsync(string petName, string userId, bool isStaff)
        {
            var name = petName.Trim();

            // Owner rule again: members only find their own pets
            var petIds = await _context.Pets
                .Where(p => p.Name == name && (isStaff || p.OwnerId == userId))
                .Select(p => p.Id)
                .ToListAsync();

            var result = new List<PetVaccinesDto>();
            foreach (var id in petIds)
            {
                var schedule = await GetVaccineScheduleAsync(id, userId, isStaff);
                if (schedule != null) result.Add(schedule);
            }
            return result;
        }

        private static VaccineDto ToDto(VaccineRecord v, DateOnly today) =>
            new(v.Id, v.VaccineName, v.DateGiven, v.NextDoseDate, GetStatus(v.NextDoseDate, today));

        public static string GetStatus(DateOnly? nextDose, DateOnly today) => nextDose switch
        {
            null => "Completed",
            var d when d < today => "Overdue",
            var d when d <= today.AddDays(30) => "Due soon",
            _ => "Scheduled"
        };
    }
}