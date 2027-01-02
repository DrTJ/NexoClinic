using System.ComponentModel.DataAnnotations;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.Models
{
    public class PlanFormViewModel
    {
        public int? Id { get; set; }

        [Required(ErrorMessage = "نام را وارد کنید")]
        [StringLength(100, ErrorMessage = "نام خیلی طولانی است")]
        public string Name { get; set; } = "";

        [StringLength(500, ErrorMessage = "توضیح خیلی طولانی است")]
        public string? Description { get; set; }

        public decimal Price { get; set; }

        [Range(1, 3660, ErrorMessage = "مدت باید بین ۱ و ۳۶۶۰ روز باشد")]
        public int Days { get; set; } = 30;

        [Range(1, 100000, ErrorMessage = "عدد درست نیست. برای نامحدود، خالی بگذارید")]
        public int? MaxServices { get; set; }

        [Range(1, 10000000, ErrorMessage = "عدد درست نیست. برای نامحدود، خالی بگذارید")]
        public int? StorageMb { get; set; }

        public int SortOrder { get; set; }

        public bool IsActive { get; set; } = true;
    }

    public class SubscriptionPageViewModel
    {
        public string ClinicTitle { get; set; } = "";
        public ClinicSubscription? Current { get; set; }
        /// <summary>It had a subscription before, so its records can be read.</summary>
        public bool HasEnded { get; set; }
        public DateTime? PaidUntil { get; set; }
        public ClinicSubscription? WaitingTransfer { get; set; }
        public SubscriptionUsage Usage { get; set; } = new(0, 0);
        public List<Plan> Plans { get; set; } = new();
        public List<ClinicSubscription> History { get; set; } = new();
        public bool OnlinePayment { get; set; }
        public string TransferInstructions { get; set; } = "";
        public bool MayBuy { get; set; }
    }

    public record ClinicSubscriptionRow(Clinic Clinic, ClinicSubscription? Current, DateTime? PaidUntil, ClinicSubscription? Waiting);

    public class ClinicSignupViewModel
    {
        /// <summary>The plan that was chosen on the home page. It is marked when the clinic comes to pay.</summary>
        public int? PlanId { get; set; }

        [Required(ErrorMessage = "نام کلینیک را وارد کنید")]
        [StringLength(200, ErrorMessage = "نام خیلی طولانی است")]
        public string ClinicTitle { get; set; } = "";

        [Required(ErrorMessage = "تلفن کلینیک را وارد کنید")]
        [StringLength(20, ErrorMessage = "شماره خیلی طولانی است")]
        public string ClinicPhone { get; set; } = "";

        [Required(ErrorMessage = "نشانی را وارد کنید")]
        [StringLength(200, ErrorMessage = "نشانی خیلی طولانی است")]
        public string Address { get; set; } = "";

        [Required(ErrorMessage = "نام را وارد کنید")]
        [StringLength(50)]
        public string FirstName { get; set; } = "";

        [Required(ErrorMessage = "نام خانوادگی را وارد کنید")]
        [StringLength(50)]
        public string LastName { get; set; } = "";

        [Required(ErrorMessage = "شماره موبایل را وارد کنید")]
        [StringLength(20)]
        public string Mobile { get; set; } = "";

        [Required(ErrorMessage = "ایمیل را وارد کنید")]
        [EmailAddress(ErrorMessage = "ایمیل درست نیست")]
        [StringLength(100)]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "رمز عبور را وارد کنید")]
        [StringLength(100)]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [Compare(nameof(Password), ErrorMessage = "دو رمز یکی نیستند")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = "";
    }
}
