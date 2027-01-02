using System.ComponentModel.DataAnnotations;

namespace RoyaClinic.Website.Models.Api
{
    public class AppointmentDto
    {
        public long AppointmentId { get; set; }
        public long PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public long ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public decimal ServicePrice { get; set; }
        public int ClinicBranchId { get; set; }
        public int ServiceDurationMinutes { get; set; }
        public long? EmployeeId { get; set; }
        public string? EmployeeName { get; set; }
        public long? RoomId { get; set; }
        public string? RoomName { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string StatusName { get; set; } = string.Empty;
        public string? ClinicalNotes { get; set; }
        public string? TreatmentNotes { get; set; }
        public string? PatientNotes { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CreateAppointmentDto
    {
        [Required]
        public long PatientId { get; set; }

        [Required]
        public long ServiceId { get; set; }

        [Required]
        public DateTime StartTime { get; set; }

        public long EmployeeId { get; set; }

        public long RoomId { get; set; }

        public string Notes { get; set; }
    }

    public class UpdateAppointmentDto
    {
        [Required]
        public DateTime StartTime { get; set; }

        public long? EmployeeId { get; set; }

        public long? RoomId { get; set; }

        public string? Notes { get; set; }
    }

    public class RescheduleAppointmentDto
    {
        [Required]
        public DateTime NewStartTime { get; set; }

        public string? Reason { get; set; }
    }
}
