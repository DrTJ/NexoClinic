using System.ComponentModel.DataAnnotations;

namespace RoyaClinic.Website.Models
{
    public class ChangePasswordViewModel
    {
        [Required(ErrorMessage = "رمز فعلی را وارد کنید")]
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = "";

        [Required(ErrorMessage = "رمز جدید را وارد کنید")]
        [StringLength(100)]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = "";

        [Compare(nameof(NewPassword), ErrorMessage = "دو رمز یکی نیستند")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = "";
    }
}
