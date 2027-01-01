using System.ComponentModel.DataAnnotations;

namespace RoyaClinic.Website.Models
{
    public class VisitEditViewModel
    {
        public long VisitId { get; set; }

        [Required(ErrorMessage = "انتخاب بیمار الزامی است.")]
        [Display(Name = "بیمار")]
        public long PatientId { get; set; }

        [Required(ErrorMessage = "انتخاب پزشک الزامی است.")]
        [Display(Name = "پزشک معالج")]
        public long PractitionerId { get; set; }

        [Display(Name = "نوبت مرتبط")]
        public long? AppointmentId { get; set; }

        [Required(ErrorMessage = "نوع ویزیت الزامی است.")]
        [Display(Name = "نوع ویزیت")]
        public int VisitTypeId { get; set; }

        [Required(ErrorMessage = "تاریخ و زمان ویزیت الزامی است.")]
        [Display(Name = "تاریخ و زمان ویزیت")]
        [DataType(DataType.DateTime)]
        public DateTime VisitDateTime { get; set; }

        [Required(ErrorMessage = "توضیحات الزامی است.")]
        [StringLength(1000, ErrorMessage = "توضیحات نمی‌تواند بیشتر از 1000 کاراکتر باشد.")]
        [Display(Name = "توضیحات")]
        public string Description { get; set; } = string.Empty;

        [StringLength(50, ErrorMessage = "کد نسخه نمی‌تواند بیشتر از 50 کاراکتر باشد.")]
        [Display(Name = "کد نسخه")]
        public string? PrescriptionCode { get; set; }

        [StringLength(2000, ErrorMessage = "جزئیات نسخه نمی‌تواند بیشتر از 2000 کاراکتر باشد.")]
        [Display(Name = "جزئیات نسخه")]
        public string PrescriptionDetails { get; set; } = string.Empty;

        [StringLength(1000, ErrorMessage = "یادداشت‌های اضافی نمی‌تواند بیشتر از 1000 کاراکتر باشد.")]
        [Display(Name = "یادداشت‌های اضافی")]
        public string AdditionalNotes { get; set; } = string.Empty;

        [Display(Name = "خدمات ارائه شده")]
        public List<long> SelectedServiceIds { get; set; } = new List<long>();
    }
}
