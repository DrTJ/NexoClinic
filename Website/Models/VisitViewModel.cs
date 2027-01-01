using System.ComponentModel.DataAnnotations;

namespace RoyaClinic.Website.Models
{
    public class VisitViewModel
    {
        public long VisitId { get; set; }

        [Display(Name = "بیمار")]
        public long PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;

        [Display(Name = "پزشک")]
        public long PractitionerId { get; set; }
        public string PractitionerName { get; set; } = string.Empty;

        [Display(Name = "نوبت مرتبط")]
        public long? AppointmentId { get; set; }

        [Display(Name = "نوع ویزیت")]
        public string VisitTypeName { get; set; } = string.Empty;

        [Display(Name = "تاریخ و زمان ویزیت")]
        [DataType(DataType.DateTime)]
        public DateTime VisitDateTime { get; set; }

        [Display(Name = "توضیحات")]
        public string Description { get; set; } = string.Empty;

        [Display(Name = "خدمات دریافت شده")]
        public string ServicesReceivedSummary { get; set; } = string.Empty;

        [Display(Name = "نسخه")]
        public bool HasPrescription { get; set; }

        [Display(Name = "مدت ویزیت (دقیقه)")]
        public int VisitDuration { get; set; }
    }
}