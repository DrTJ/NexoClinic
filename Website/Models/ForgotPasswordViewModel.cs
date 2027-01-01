using System.ComponentModel.DataAnnotations;

namespace RoyaClinic.Website.Models
{
    public class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "ایمیل الزامی است")]
        [EmailAddress(ErrorMessage = "فرمت ایمیل نامعتبر است")]
        [Display(Name = "ایمیل")]
        public string Email { get; set; } = string.Empty;
    }
}

