using System.ComponentModel.DataAnnotations;

namespace AssetX_MVC.Models
{
    public class SignInForm
    {
        [Required(ErrorMessage = "Enter your work email.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [Display(Name = "Work email")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Enter your password.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [Display(Name = "Remember me")]
        public bool RememberMe { get; set; } = true;
    }

    public class RegisterForm
    {
        [Required(ErrorMessage = "Enter your company name.")]
        [StringLength(200, MinimumLength = 2, ErrorMessage = "Company name must be between 2 and 200 characters.")]
        [Display(Name = "Company name")]
        public string CompanyName { get; set; } = "";

        [Required(ErrorMessage = "Enter your work email.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(256)]
        [Display(Name = "Work email")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Enter a phone number.")]
        [RegularExpression(@"^\+?[0-9\s\-]{7,20}$", ErrorMessage = "Enter a valid phone number.")]
        [Display(Name = "Phone")]
        public string Phone { get; set; } = "";

        [Required(ErrorMessage = "Enter your company address.")]
        [StringLength(300)]
        [Display(Name = "Company address")]
        public string Address { get; set; } = "";

        [Required(ErrorMessage = "Choose a password.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Use at least 8 characters.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = "Confirm your password.")]
        [Compare(nameof(Password), ErrorMessage = "The passwords don't match.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        public string ConfirmPassword { get; set; } = "";
    }

    public class AuthPageViewModel
    {
        public string Tab { get; set; } = "signin";
        public string? ReturnUrl { get; set; }
        public SignInForm SignIn { get; set; } = new();
        public RegisterForm Register { get; set; } = new();
        public string? Message { get; set; }
        public string? UnconfirmedEmail { get; set; }
    }

    public class CheckEmailViewModel
    {
        public string Email { get; set; } = "";
        public string ConfirmUrl { get; set; } = "";
    }

    public class ConfirmEmailViewModel
    {
        public bool Success { get; set; }
        public bool Expired { get; set; }
        public string? Email { get; set; }
        public string? CompanyName { get; set; }
    }
}
