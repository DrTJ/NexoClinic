using System.ComponentModel.DataAnnotations;

namespace RoyaClinic.Website.Models
{
    public class RescheduleViewModel
    {
        public long AppointmentId { get; set; }

        [Display(Name = "Patient")]
        public string PatientName { get; set; } = null!;

        [Display(Name = "Employee")]
        public string EmployeeName { get; set; } = null!;

        [Display(Name = "Service")]
        public string ServiceName { get; set; } = null!;

        [Display(Name = "Current Date")]
        [DataType(DataType.Date)]
        public DateOnly CurrentDate { get; set; }

        [Display(Name = "Current Time")]
        [DataType(DataType.Time)]
        public TimeOnly CurrentTime { get; set; }

        [Required(ErrorMessage = "New date is required")]
        [Display(Name = "New Date")]
        [DataType(DataType.Date)]
        public DateOnly NewDate { get; set; }

        [Required(ErrorMessage = "New time is required")]
        [Display(Name = "New Time")]
        [DataType(DataType.Time)]
        public TimeOnly NewTime { get; set; }

        [Display(Name = "Room")]
        public long? RoomId { get; set; }

        // Hidden field for employee ID (needed for validation)
        public long EmployeeId { get; set; }
    }
}
