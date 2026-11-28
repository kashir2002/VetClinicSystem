using System.ComponentModel.DataAnnotations;

namespace VetClinic.ViewModels
{
    public class VetLoginViewModel
    {
        public int VeterinarianId { get; set; }

        public string VetName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}