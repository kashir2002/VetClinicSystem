using System.ComponentModel.DataAnnotations;

namespace VetClinic.Models
{
    public class ClinicHour : IValidatableObject
    {
        public int Id { get; set; }

        [Display(Name = "Day")]
        public DayOfWeek DayOfWeek { get; set; }

        [Display(Name = "Open")]
        public bool IsOpen { get; set; }

        [DataType(DataType.Time)]
        [Display(Name = "Opens at")]
        public TimeOnly? OpenTime { get; set; }

        [DataType(DataType.Time)]
        [Display(Name = "Closes at")]
        public TimeOnly? CloseTime { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            // A closed day needs no times
            if (!IsOpen) yield break;

            if (OpenTime == null || CloseTime == null)
            {
                yield return new ValidationResult(
                    $"{DayOfWeek}: enter both the opening and the closing time.",
                    new[] { nameof(OpenTime) });
            }
            else if (CloseTime <= OpenTime)
            {
                yield return new ValidationResult(
                    $"{DayOfWeek}: the closing time must be after the opening time.",
                    new[] { nameof(CloseTime) });
            }
        }
    }
}