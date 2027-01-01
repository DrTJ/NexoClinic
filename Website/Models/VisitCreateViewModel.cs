using System.ComponentModel.DataAnnotations;

namespace RoyaClinic.Website.Models
{
    public class VisitCreateViewModel
    {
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

        [Display(Name = "خدمات ارائه شده")]
        public List<long> SelectedServiceIds { get; set; } = new List<long>();
    }
}