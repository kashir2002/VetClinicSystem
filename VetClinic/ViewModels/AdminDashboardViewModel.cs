namespace VetClinic.ViewModels
{
    public class AdminDashboardViewModel
    {
        // Numbers for the cards
        public int PendingCount { get; set; }
        public int TodayCount { get; set; }
        public int MemberCount { get; set; }
        public int PetCount { get; set; }
        public int VetCount { get; set; }
        public int ServiceCount { get; set; }
        public decimal MonthRevenue { get; set; }

        // Lists
        public List<Appointment> PendingAppointments { get; set; } = new();
        public List<Appointment> TodayAppointments { get; set; } = new();
    }
}