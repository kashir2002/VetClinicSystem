using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
    public class CompleteAppointmentViewModel
    {
        public int AppointmentId { get; set; }

        [Required(ErrorMessage = "Please write an exam note.")]
        [StringLength(2000)]
        [Display(Name = "Exam note")]
        public string ExamNote { get; set; } = string.Empty;

        // For display only (not sent back by the form)
        public Appointment? Appointment { get; set; }
    }
}