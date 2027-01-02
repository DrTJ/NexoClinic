using System.ComponentModel.DataAnnotations;

namespace RoyaClinic.Website.Models.Api
{
    public class VisitDto
    {
        public long VisitId { get; set; }
        public long? AppointmentId { get; set; }
        public long PatientId { get; set; }
        public int ClinicBranchId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public long? EmployeeId { get; set; }
        public string? EmployeeName { get; set; }
        public long? VisitTypeId { get; set; }
        public string? VisitTypeName { get; set; }
        public DateTime VisitDate { get; set; }
        public string? Diagnosis { get; set; }
        public string? Treatment { get; set; }
        public string? Notes { get; set; }
        public int? DurationMinutes { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<VisitServiceDto> Services { get; set; } = new List<VisitServiceDto>();
    }

    public class VisitServiceDto
    {
        public long VisitId { get; set; }
        public long ServiceId { get; set; }
        public long EmployeeId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public decimal ServicePrice { get; set; }
        public string? Notes { get; set; }
    }

    public class CreateVisitDto
    {
        public long? AppointmentId { get; set; }

        [Required]
        public long PatientId { get; set; }

        public long EmployeeId { get; set; }

        public int VisitTypeId { get; set; }

        [Required]
        public DateTime VisitDate { get; set; }

        public string? Diagnosis { get; set; }

        public string? Treatment { get; set; }

        public string? Notes { get; set; }

        public int? DurationMinutes { get; set; }

        public List<CreateVisitServiceDto> Services { get; set; } = new List<CreateVisitServiceDto>();
    }

    public class CreateVisitServiceDto
    {
        [Required]
        public long ServiceId { get; set; }

        public string? Notes { get; set; }
    }

    public class UpdateVisitDto
    {
        public long? EmployeeId { get; set; }

        public int? VisitTypeId { get; set; }

        public DateTime? VisitDate { get; set; }

        public string? Diagnosis { get; set; }

        public string? Treatment { get; set; }

        public string? Notes { get; set; }

        public int? DurationMinutes { get; set; }
    }
}
