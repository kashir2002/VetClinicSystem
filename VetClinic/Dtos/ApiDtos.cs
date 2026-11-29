using System.ComponentModel.DataAnnotations;

namespace VetClinic.Dtos
{
    // ---------- Responses (what the API sends) ----------

    public record ServiceDto(int Id, string Name, int DurationMinutes, decimal Price);

    public record VetDto(
        int Id,
        string FullName,
        string? Phone,
        List<string> Specialties,
        List<string> Services);

    public record AvailableSlotDto(
        int VeterinarianId,
        string VeterinarianName,
        DateTime Start,
        DateTime End);

    public record VaccineDto(
        int Id,
        string VaccineName,
        DateOnly DateGiven,
        DateOnly? NextDoseDate,
        string Status);

    public record PetVaccinesDto(
        int PetId,
        string PetName,
        string Species,
        List<VaccineDto> History,
        List<VaccineDto> Upcoming,
        List<VaccineDto> Overdue);

    public record AppointmentDto(
        int Id,
        string PetName,
        string ServiceName,
        string VeterinarianName,
        DateTime Start,
        DateTime End,
        decimal Price,
        string Status);

    public record ServiceReportDto(
        int ServiceId,
        string ServiceName,
        int AppointmentCount,
        decimal Revenue);

    // ---------- Requests (what the API receives) ----------

    public class CreateAppointmentDto
    {
        [Required] public int? PetId { get; set; }
        [Required] public int? ServiceId { get; set; }
        [Required] public int? VeterinarianId { get; set; }
        [Required] public DateTime? Start { get; set; }
    }
}