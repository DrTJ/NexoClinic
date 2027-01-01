using System.ComponentModel.DataAnnotations;

namespace RoyaClinic.Website.Models
{
    public class PatientVisitHistoryViewModel
    {
        public long PatientId { get; set; }

        [Display(Name = "نام بیمار")]
        public string PatientName { get; set; } = string.Empty;

        [Display(Name = "کل ویزیت‌ها")]
        public int TotalVisits { get; set; }

        [Display(Name = "مجموع هزینه‌ها")]
        [DataType(DataType.Currency)]
        public decimal TotalSpent { get; set; }

        [Display(Name = "آخرین ویزیت")]
        [DataType(DataType.Date)]
        public DateTime? LastVisitDate { get; set; }

        [Display(Name = "میانگین مدت ویزیت (دقیقه)")]
        public double AverageVisitDuration { get; set; }

        [Display(Name = "تاریخچه ویزیت‌ها")]
        public List<VisitHistoryItemViewModel> Visits { get; set; } = new List<VisitHistoryItemViewModel>();
    }

    public class VisitHistoryItemViewModel
    {
        public long VisitId { get; set; }

        [Display(Name = "تاریخ و زمان")]
        [DataType(DataType.DateTime)]
        public DateTime VisitDateTime { get; set; }

        [Display(Name = "پزشک")]
        public string PractitionerName { get; set; } = string.Empty;

        [Display(Name = "نوع ویزیت")]
        public string VisitTypeName { get; set; } = string.Empty;

        [Display(Name = "توضیحات")]
        public string Description { get; set; } = string.Empty;

        [Display(Name = "تعداد خدمات")]
        public int ServicesCount { get; set; }

        [Display(Name = "مجموع هزینه")]
        [DataType(DataType.Currency)]
        public decimal TotalCost { get; set; }

        [Display(Name = "نسخه")]
        public bool HasPrescription { get; set; }
    }
}