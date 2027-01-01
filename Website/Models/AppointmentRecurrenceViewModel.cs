using System.ComponentModel.DataAnnotations;

namespace RoyaClinic.Website.Models
{
    public class AppointmentRecurrenceViewModel
    {
        [Required(ErrorMessage = "Patient is required")]
        [Display(Name = "Patient")]
        public int PatientId { get; set; }

        [Required(ErrorMessage = "Employee is required")]
        [Display(Name = "Employee")]
        public long EmployeeId { get; set; }

        [Required(ErrorMessage = "Service is required")]
        [Display(Name = "Service")]
        public int ServiceId { get; set; }

        [Required(ErrorMessage = "Room is required")]
        [Display(Name = "Room")]
        public long? RoomId { get; set; }

        [Required(ErrorMessage = "Start date is required")]
        [Display(Name = "Start Date")]
        [DataType(DataType.Date)]
        public DateOnly StartDate { get; set; }

        [Required(ErrorMessage = "Start time is required")]
        [Display(Name = "Start Time")]
        [DataType(DataType.Time)]
        public TimeOnly StartTime { get; set; }

        [Required(ErrorMessage = "Recurrence pattern is required")]
        [Display(Name = "Recurrence Pattern")]
        public string RecurrencePattern { get; set; } = "Weekly";

        [Required(ErrorMessage = "Interval is required")]
        [Display(Name = "Repeat Every")]
        [Range(1, 52, ErrorMessage = "Interval must be between 1 and 52")]
        public int Interval { get; set; } = 1;

        [Display(Name = "Days of Week (for weekly)")]
        [StringLength(50)]
        public string? DaysOfWeek { get; set; }

        [Display(Name = "End Date")]
        [DataType(DataType.Date)]
        public DateOnly? EndDate { get; set; }

        [Display(Name = "Number of Occurrences")]
        [Range(1, 365, ErrorMessage = "Occurrences must be between 1 and 365")]
        public int? Occurrences { get; set; }

        [Display(Name = "Notes")]
        [StringLength(500)]
        public string? Notes { get; set; }
    }
}
