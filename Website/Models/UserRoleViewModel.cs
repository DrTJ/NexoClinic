using System.ComponentModel.DataAnnotations;

namespace RoyaClinic.Website.Models
{
    public class UserRoleViewModel
    {
        public int UserId { get; set; }

        [Display(Name = "نام کاربری")]
        public string UserName { get; set; } = string.Empty;

        [Display(Name = "ایمیل")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "نام کارمند")]
        public string EmployeeName { get; set; } = string.Empty;

        [Display(Name = "نقش‌های فعلی")]
        public List<string> CurrentRoles { get; set; } = new List<string>();

        [Display(Name = "نقش‌های موجود")]
        public List<string> AvailableRoles { get; set; } = new List<string>();
    }

    public class UserRoleEditViewModel
    {
        public string UserId { get; set; } = string.Empty;

        [Display(Name = "نام کاربری")]
        public string UserName { get; set; } = string.Empty;

        [Display(Name = "ایمیل")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "نام کارمند")]
        public string EmployeeName { get; set; } = string.Empty;

        [Display(Name = "نقش‌های فعلی")]
        public List<string> CurrentRoles { get; set; } = new List<string>();

        [Display(Name = "نقش‌های انتخاب شده")]
        public List<string> SelectedRoles { get; set; } = new List<string>();
    }

    public class UserRoleCreateViewModel
    {
        [Required(ErrorMessage = "نام کاربری الزامی است.")]
        [Display(Name = "نام کاربری")]
        public string UserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "ایمیل الزامی است.")]
        [EmailAddress(ErrorMessage = "ایمیل معتبر نیست.")]
        [Display(Name = "ایمیل")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "رمز عبور الزامی است.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "رمز عبور باید حداقل 6 کاراکتر باشد.")]
        [DataType(DataType.Password)]
        [Display(Name = "رمز عبور")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "تکرار رمز عبور الزامی است.")]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "رمز عبور و تکرار آن باید یکسان باشند.")]
        [Display(Name = "تکرار رمز عبور")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Display(Name = "نقش‌های انتخاب شده")]
        public List<string> SelectedRoles { get; set; } = new List<string>();
    }

    public class UserDetailsViewModel
    {
        public int UserId { get; set; }

        [Display(Name = "نام کاربری")]
        public string UserName { get; set; } = string.Empty;

        [Display(Name = "ایمیل")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "شماره تلفن")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Display(Name = "نام کارمند")]
        public string EmployeeName { get; set; } = string.Empty;

        [Display(Name = "نقش‌های فعلی")]
        public List<string> CurrentRoles { get; set; } = new List<string>();

        [Display(Name = "تاریخ ایجاد")]
        public DateTime? CreatedDate { get; set; }

        [Display(Name = "آخرین ورود")]
        public DateTime? LastLogin { get; set; }

        [Display(Name = "وضعیت قفل")]
        public bool IsLockedOut { get; set; }

        [Display(Name = "کلایم‌های کاربر")]
        public List<UserClaimViewModel> UserClaims { get; set; } = new List<UserClaimViewModel>();

        [Display(Name = "توکن‌های کاربر")]
        public List<UserTokenViewModel> UserTokens { get; set; } = new List<UserTokenViewModel>();

        [Display(Name = "ورودهای خارجی")]
        public List<UserLoginViewModel> UserLogins { get; set; } = new List<UserLoginViewModel>();
    }

    public class UserClaimViewModel
    {
        public int Id { get; set; }

        [Display(Name = "نوع کلایم")]
        public string ClaimType { get; set; } = string.Empty;

        [Display(Name = "مقدار کلایم")]
        public string ClaimValue { get; set; } = string.Empty;
    }

    public class UserTokenViewModel
    {
        public string LoginProvider { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
    }

    public class UserLoginViewModel
    {
        public string LoginProvider { get; set; } = string.Empty;
        public string ProviderKey { get; set; } = string.Empty;
        public string ProviderDisplayName { get; set; } = string.Empty;
    }

    public class UserEditViewModel
    {
        [Display(Name = "کلینیک")]
        public int? ClinicId { get; set; }

        public string UserId { get; set; } = string.Empty;

        [Required(ErrorMessage = "نام کاربری الزامی است.")]
        [Display(Name = "نام کاربری")]
        public string UserName { get; set; } = string.Empty;

        [Required(ErrorMessage = "ایمیل الزامی است.")]
        [EmailAddress(ErrorMessage = "ایمیل معتبر نیست.")]
        [Display(Name = "ایمیل")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "شماره تلفن")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Display(Name = "نام کارمند")]
        public string EmployeeName { get; set; } = string.Empty;

        [Display(Name = "نقش‌های انتخاب شده")]
        public List<string> SelectedRoles { get; set; } = new List<string>();
    }

    public class RoleViewModel
    {
        public int Id { get; set; }

        [Display(Name = "نام نقش")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "نام نرمالایز شده")]
        public string NormalizedName { get; set; } = string.Empty;

        [Display(Name = "تعداد کاربران")]
        public int UserCount { get; set; }
    }

    public class RoleDetailsViewModel
    {
        public int Id { get; set; }

        [Display(Name = "نام نقش")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "نام نرمالایز شده")]
        public string NormalizedName { get; set; } = string.Empty;

        [Display(Name = "کاربران")]
        public List<UserRoleViewModel> Users { get; set; } = new List<UserRoleViewModel>();

        [Display(Name = "کلایم‌های نقش")]
        public List<RoleClaimViewModel> RoleClaims { get; set; } = new List<RoleClaimViewModel>();
    }

    public class RoleClaimViewModel
    {
        public int Id { get; set; }

        [Display(Name = "نوع کلایم")]
        public string ClaimType { get; set; } = string.Empty;

        [Display(Name = "مقدار کلایم")]
        public string ClaimValue { get; set; } = string.Empty;
    }

    public class RoleCreateViewModel
    {
        [Required(ErrorMessage = "نام نقش الزامی است.")]
        [Display(Name = "نام نقش")]
        public string Name { get; set; } = string.Empty;
    }

    public class RoleEditViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "نام نقش الزامی است.")]
        [Display(Name = "نام نقش")]
        public string Name { get; set; } = string.Empty;
    }
}
