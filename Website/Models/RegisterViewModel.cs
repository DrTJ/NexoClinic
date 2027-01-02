using System.ComponentModel.DataAnnotations;

namespace RoyaClinic.Website.Models
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "نام لازم است")]
        [StringLength(50, ErrorMessage = "نام نباید بیشتر از 50 کاراکتر باشد")]
        [Display(Name = "نام")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "نام خانوادگی لازم است")]
        [StringLength(50, ErrorMessage = "نام خانوادگی نباید بیشتر از 50 کاراکتر باشد")]
        [Display(Name = "نام خانوادگی")]
        public string LastName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(50, ErrorMessage = "نام کاربری باید بین 3 و 50 نویسه باشد", MinimumLength = 3)]
        public string UserName { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        [StringLength(100, ErrorMessage = "رمز باید دست‌کم 6 نویسه باشد", MinimumLength = 6)]
        public string Password { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "دو رمز یکی نیستند")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [StringLength(20)]
        public string? PhoneNumber { get; set; }
    }
}
