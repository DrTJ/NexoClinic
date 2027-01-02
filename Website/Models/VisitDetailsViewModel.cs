using System.ComponentModel.DataAnnotations;

namespace RoyaClinic.Website.Models
{
    public class VisitDetailsViewModel
    {
        public long VisitId { get; set; }

        [Display(Name = "بیمار")]
        public long PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;

        [Display(Name = "پزشک معالج")]
        public long PractitionerId { get; set; }
        public string PractitionerName { get; set; } = string.Empty;

        [Display(Name = "نوبت مرتبط")]
        public long? AppointmentId { get; set; }

        [Display(Name = "نوع ویزیت")]
        public string VisitTypeName { get; set; } = string.Empty;

        [Display(Name = "تاریخ و زمان ویزیت")]
        [DataType(DataType.DateTime)]
        public DateTime VisitDateTime { get; set; }

        public bool IsCompleted { get; set; }

        [Display(Name = "توضیحات")]
        public string Description { get; set; } = string.Empty;

        [Display(Name = "کد نسخه")]
        public string? PrescriptionCode { get; set; }

        [Display(Name = "جزئیات نسخه")]
        public string PrescriptionDetails { get; set; } = string.Empty;

        [Display(Name = "یادداشت‌های اضافی")]
        public string AdditionalNotes { get; set; } = string.Empty;

        [Display(Name = "خدمات دریافت شده")]
        public string ServicesReceivedSummary { get; set; } = string.Empty;

        [Display(Name = "مدت ویزیت (دقیقه)")]
        public int VisitDuration { get; set; }

        [Display(Name = "خدمات")]
        public List<VisitServiceViewModel> Services { get; set; } = new List<VisitServiceViewModel>();

        [Display(Name = "مجموع هزینه")]
        [DataType(DataType.Currency)]
        public decimal TotalCost { get; set; }

        // Bill information if exists
        [Display(Name = "شماره فاکتور")]
        public long? BillId { get; set; }
        public string? BillNumber { get; set; }
        public string? BillStatus { get; set; }
    }

    public class VisitServiceViewModel
    {
        public long ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;

        [Display(Name = "تعداد")]
        public int Quantity { get; set; }

        [Display(Name = "قیمت واحد")]
        [DataType(DataType.Currency)]
        public decimal UnitPrice { get; set; }

        [Display(Name = "مجموع قیمت")]
        [DataType(DataType.Currency)]
        public decimal TotalPrice { get; set; }

        [Display(Name = "یادداشت‌ها")]
        public string Notes { get; set; } = string.Empty;
    }
}