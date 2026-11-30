namespace VetClinic.ViewModels
{
    public class HomeViewModel
    {
        public List<Service> Services { get; set; } = new();
        public List<Veterinarian> Vets { get; set; } = new();
        public List<ClinicHour> ClinicHours { get; set; } = new();
    }
}