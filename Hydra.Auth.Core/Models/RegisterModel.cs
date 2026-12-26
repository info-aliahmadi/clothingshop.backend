using Hydra.Kernel.Constants;
using System.ComponentModel.DataAnnotations;

namespace Hydra.Auth.Models
{
    public record RegisterModel
    {
        [MaxLength(InputLengthLimits.UserName)]
        public string Name { get; set; }

        [MaxLength(InputLengthLimits.UserEmail)]
        public string? UserName { get; set; }

        [Required]
        [EmailAddress]
        [MaxLength(InputLengthLimits.UserEmail)]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Required]
        [StringLength(InputLengthLimits.Password, ErrorMessage = "The {0} must be at least {2} characters long.", MinimumLength = 6)]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; }

        [Phone]
        [MaxLength(InputLengthLimits.Phone)]
        public string? PhoneNumber { get; set; }
    }
}
