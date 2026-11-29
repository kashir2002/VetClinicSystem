using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetClinic.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [StringLength(100)]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;
         public List<Pet> Pets { get; set; } = new();

        // SHA-256 hash of the user's MCP access token (never the token itself)
        [StringLength(64)]
        public string? McpTokenHash { get; set; }
    }
}