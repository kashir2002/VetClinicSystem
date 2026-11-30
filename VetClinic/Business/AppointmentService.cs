using Microsoft.EntityFrameworkCore;
using VetClinic.Data;

namespace VetClinic.Business
{
    public class AppointmentService : IAppointmentService
    {
        private readonly ApplicationDbContext _context;

        // Only these statuses block a time slot (a rejected appointment frees it again)
        private static readonly AppointmentStatus[] ActiveStatuses =
        {
            AppointmentStatus.Pending,
            AppointmentStatus.Approved
        };
        // Slots are offered every 15 minutes
        private const int SlotStepMinutes = 15;

        public AppointmentService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<BookingResult> BookAsync(string ownerId, int petId, int serviceId, int vetId, DateTime start)
        {
            // 1. Not in the past
            if (start <= DateTime.Now)
                return BookingResult.Fail("The appointment time must be in the future.");


            // 2. The pet must exist AND belong to this owner
            var pet = await _context.Pets
                .FirstOrDefaultAsync(p => p.Id == petId && p.OwnerId == ownerId);
            if (pet == null)
                return BookingResult.Fail("Pet not found.");

            // 3. The service must exist
            var service = await _context.Services.FindAsync(serviceId);
            if (service == null)
                return BookingResult.Fail("Service not found.");

            // 4. The vet must exist and offer this service
            var vet = await _context.Veterinarians
                .Include(v => v.Services)
                .FirstOrDefaultAsync(v => v.Id == vetId);
            if (vet == null)
                return BookingResult.Fail("Veterinarian not found.");
            if (!vet.Services.Any(s => s.Id == serviceId))
                return BookingResult.Fail($"{vet.FullName} does not offer {service.Name}.");

            // The service duration decides when the appointment ends
            var end = start.AddMinutes(service.DurationMinutes);
            if (end.Date != start.Date)
                return BookingResult.Fail("The appointment must end on the same day.");

            // 5. The whole appointment must fit inside one of the vet's working-hour slots
            var startTime = TimeOnly.FromDateTime(start);
            var endTime = TimeOnly.FromDateTime(end);

            // 5a. The clinic must be open for the whole appointment
            var clinic = await _context.ClinicHours.FirstOrDefaultAsync(h => h.DayOfWeek == start.DayOfWeek);
            if (clinic == null || !clinic.IsOpen)
                return BookingResult.Fail($"The clinic is closed on {start:dddd}.");
            if (startTime < clinic.OpenTime || endTime > clinic.CloseTime)
                return BookingResult.Fail($"On {start:dddd} the clinic is open {clinic.OpenTime:HH:mm}–{clinic.CloseTime:HH:mm}.");

            bool withinHours = await _context.Availabilities.AnyAsync(a =>
                a.VeterinarianId == vetId &&
                a.DayOfWeek == start.DayOfWeek &&
                a.StartTime <= startTime &&
                a.EndTime >= endTime);

            if (!withinHours)
                return BookingResult.Fail(
                    $"{vet.FullName} is not available on {start:dddd} from {start:HH:mm} to {end:HH:mm} " +
                    $"({service.Name} takes {service.DurationMinutes} minutes).");

            // 6. No overlap with the vet's other active appointments (same formula as availability!)
            var vetClash = await _context.Appointments
                .Where(a => a.VeterinarianId == vetId && ActiveStatuses.Contains(a.Status))
                .Where(a => a.StartTime < end && start < a.StartTime.AddMinutes(a.DurationMinutes))
                .OrderBy(a => a.StartTime)
                .FirstOrDefaultAsync();

            if (vetClash != null)
                return BookingResult.Fail(
                    $"{vet.FullName} already has an appointment from {vetClash.StartTime:HH:mm} " +
                    $"to {vetClash.EndTime:HH:mm}. Please choose another time.");

            // 7. The pet can't be in two appointments at once
            bool petClash = await _context.Appointments
                .Where(a => a.PetId == petId && ActiveStatuses.Contains(a.Status))
                .AnyAsync(a => a.StartTime < end && start < a.StartTime.AddMinutes(a.DurationMinutes));

            if (petClash)
                return BookingResult.Fail($"{pet.Name} already has another appointment at that time.");

            // All rules passed: create the appointment as Pending
            var appointment = new Appointment
            {
                PetId = petId,
                VeterinarianId = vetId,
                ServiceId = serviceId,
                StartTime = start,
                DurationMinutes = service.DurationMinutes,
                Price = service.Price,
                Status = AppointmentStatus.Pending,
                CreatedAt = DateTime.Now
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();
            return BookingResult.Ok(appointment);
        }
        public async Task<List<AvailableSlotDto>?> GetAvailableSlotsAsync(int serviceId, DateOnly date)
        {
            var service = await _context.Services.FindAsync(serviceId);
            if (service == null) return null;
            // No slots if the clinic is closed that day
            var clinic = await _context.ClinicHours.FirstOrDefaultAsync(h => h.DayOfWeek == date.DayOfWeek);
            if (clinic == null || !clinic.IsOpen || clinic.OpenTime == null || clinic.CloseTime == null)
                return new List<AvailableSlotDto>();

            var duration = service.DurationMinutes;
            var dayStart = date.ToDateTime(TimeOnly.MinValue);
            var dayEnd = dayStart.AddDays(1);

            // 1. Vets who offer this service, with only that weekday's working hours
            var vets = await _context.Veterinarians
                .Where(v => v.Services.Any(s => s.Id == serviceId))
                .Include(v => v.Availabilities.Where(a => a.DayOfWeek == date.DayOfWeek))
                .ToListAsync();

            // 2. Their active appointments on that day (one query for all vets)
            var vetIds = vets.Select(v => v.Id).ToList();
            var booked = await _context.Appointments
                .Where(a => vetIds.Contains(a.VeterinarianId)
                         && ActiveStatuses.Contains(a.Status)
                         && a.StartTime >= dayStart && a.StartTime < dayEnd)
                .Select(a => new { a.VeterinarianId, a.StartTime, a.DurationMinutes })
                .ToListAsync();

            // 3. Walk through each working-hour window in 15-minute steps
            var slots = new List<AvailableSlotDto>();
            var now = DateTime.Now;

            foreach (var vet in vets)
            {
                foreach (var window in vet.Availabilities)
                {
                    // Only the part of the vet's window that is inside clinic hours
                    var from = window.StartTime > clinic.OpenTime.Value ? window.StartTime : clinic.OpenTime.Value;
                    var to = window.EndTime < clinic.CloseTime.Value ? window.EndTime : clinic.CloseTime.Value;

                    var slotStart = date.ToDateTime(from);
                    var windowEnd = date.ToDateTime(to);

                    while (slotStart.AddMinutes(duration) <= windowEnd)
                    {
                        var slotEnd = slotStart.AddMinutes(duration);

                        // Same overlap formula as always
                        bool taken = booked.Any(b =>
                            b.VeterinarianId == vet.Id &&
                            b.StartTime < slotEnd &&
                            slotStart < b.StartTime.AddMinutes(b.DurationMinutes));

                        if (!taken && slotStart > now)
                        {
                            slots.Add(new AvailableSlotDto(vet.Id, vet.FullName, slotStart, slotEnd));
                        }

                        slotStart = slotStart.AddMinutes(SlotStepMinutes);
                    }
                }
            }

            return slots.OrderBy(s => s.Start).ThenBy(s => s.VeterinarianName).ToList();
        }

        public async Task<string?> ChangeStatusAsync(int appointmentId, AppointmentStatus newStatus, string userId, bool isAdmin)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Veterinarian)
                .FirstOrDefaultAsync(a => a.Id == appointmentId);

            if (appointment == null)
                return "Appointment not found.";

            if (!CanManage(appointment, userId, isAdmin))
                return "You can only manage your own appointments.";

            if (newStatus != AppointmentStatus.Approved && newStatus != AppointmentStatus.Rejected)
                return "Invalid status.";

            if (appointment.Status != AppointmentStatus.Pending)
                return "Only pending appointments can be approved or rejected.";

            appointment.Status = newStatus;
            await _context.SaveChangesAsync();
            return null; // success
        }

        public async Task<string?> CompleteAsync(int appointmentId, string examNote, string userId, bool isAdmin)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Veterinarian)
                .FirstOrDefaultAsync(a => a.Id == appointmentId);

            if (appointment == null)
                return "Appointment not found.";

            if (!CanManage(appointment, userId, isAdmin))
                return "You can only manage your own appointments.";

            // Approved -> Completed, or edit the note of an already completed one
            if (appointment.Status != AppointmentStatus.Approved &&
                appointment.Status != AppointmentStatus.Completed)
                return "Only approved appointments can be completed.";

            if (string.IsNullOrWhiteSpace(examNote))
                return "Please write an exam note.";

            appointment.ExamNote = examNote.Trim();
            appointment.Status = AppointmentStatus.Completed;
            await _context.SaveChangesAsync();
            return null; // success
        }

        public async Task<string?> CancelAsync(int appointmentId, string ownerId)
        {
            // Owner rule: the appointment must be for one of this user's pets
            var appointment = await _context.Appointments
                .Include(a => a.Pet)
                .FirstOrDefaultAsync(a => a.Id == appointmentId && a.Pet!.OwnerId == ownerId);

            if (appointment == null)
                return "Appointment not found.";

            if (appointment.Status != AppointmentStatus.Pending &&
                appointment.Status != AppointmentStatus.Approved)
                return "Only pending or approved appointments can be cancelled.";

            if (appointment.StartTime <= DateTime.Now)
                return "Past appointments cannot be cancelled.";

            appointment.Status = AppointmentStatus.Cancelled;
            await _context.SaveChangesAsync();
            return null; // success
        }

        // Admin can manage every appointment; a vet only their own
        private static bool CanManage(Appointment appointment, string userId, bool isAdmin)
        {
            return isAdmin || appointment.Veterinarian?.UserId == userId;
        }
    }
}