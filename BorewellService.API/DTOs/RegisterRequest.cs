using System.ComponentModel.DataAnnotations;

namespace BorewellService.API.DTOs
{
    public class RegisterRequest
    {
        [Required]
        [RegularExpression(@"^[A-Za-z ]+$", ErrorMessage = "Name can contain only letters and spaces.")]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [RegularExpression(@"^[0-9]{10}$", ErrorMessage = "Phone number must contain exactly 10 digits.")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;

        [Required]
        public string Role { get; set; } = string.Empty;
    }
}