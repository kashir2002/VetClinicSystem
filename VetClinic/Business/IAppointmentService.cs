namespace VetClinic.Business
{
    public interface IAppointmentService
    {
        Task<BookingResult> BookAsync(string ownerId, int petId, int serviceId, int vetId, DateTime start);

        // Returns null on success, or an error message
        Task<string?> ChangeStatusAsync(int appointmentId, AppointmentStatus newStatus, string userId, bool isAdmin);

        // Sets status to Completed and saves the exam note. Returns null on success, or an error.
        Task<string?> CompleteAsync(int appointmentId, string examNote, string userId, bool isAdmin);

        // Free slots for a service on a date (null if the service doesn't exist)
        Task<List<AvailableSlotDto>?> GetAvailableSlotsAsync(int serviceId, DateOnly date);

        // A member cancels one of their own future Pending/Approved appointments. Returns null on success, or an error.
        Task<string?> CancelAsync(int appointmentId, string ownerId);
    }
}