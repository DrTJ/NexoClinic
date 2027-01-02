using System.ComponentModel.DataAnnotations;

namespace RoyaClinic.Website.Models
{
    public class ServicePriceFormViewModel
    {
        public int? Id { get; set; }

        [Range(1, long.MaxValue, ErrorMessage = "خدمت را انتخاب کنید")]
        public long ServiceId { get; set; }

        public int? ClinicId { get; set; }

        public long? PatientId { get; set; }

        [Range(0, 9999999999999999, ErrorMessage = "قیمت نمی‌تواند منفی باشد")]
        public decimal Price { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
