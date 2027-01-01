using System.ComponentModel.DataAnnotations;

namespace RoyaClinic.Website.Models
{
    public class WaitlistViewModel
    {
        [Required(ErrorMessage = "Patient is required")]
        [Display(Name = "Patient")]
        public int PatientId { get; set; }

        [Required(ErrorMessage = "Service is required")]
        [Display(Name = "Service")]
        public int ServiceId { get; set; }

        [Display(Name = "Preferred Employee")]
        public long? EmployeeId { get; set; }

        [Display(Name = "Preferred Date From")]
        [DataType(DataType.Date)]
        public DateOnly? PreferredDateFrom { get; set; }

        [Display(Name = "Preferred Date To")]
        [DataType(DataType.Date)]
        public DateOnly? PreferredDateTo { get; set; }

        [Display(Name = "Preferred Time From")]
        [DataType(DataType.Time)]
        public TimeOnly? PreferredTimeFrom { get; set; }

        [Display(Name = "Preferred Time To")]
        [DataType(DataType.Time)]
        public TimeOnly? PreferredTimeTo { get; set; }

        [Required(ErrorMessage = "Priority is required")]
        [Display(Name = "Priority")]
        [Range(1, 3, ErrorMessage = "Priority must be between 1 (Low) and 3 (High)")]
        public int Priority { get; set; } = 1;

        [Display(Name = "Notes")]
        [StringLength(500)]
        public string? Notes { get; set; }

        [Display(Name = "Expiration Date")]
        [DataType(DataType.Date)]
        public DateOnly? ExpiresAt { get; set; }
    }
}
