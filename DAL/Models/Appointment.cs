using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("Appointments", Schema = "dbo")]
[Index("AppointmentDate", Name = "IX_Appointments_AppointmentDate")]
[Index("AppointmentDate", "AppointmentTime", Name = "IX_Appointments_DateTime")]
[Index("EmployeeId", Name = "IX_Appointments_DoctorId")]
[Index("PatientId", Name = "IX_Appointments_PatientId")]
[Index("ServiceId", Name = "IX_Appointments_ServiceId")]
[Index("Status", Name = "IX_Appointments_Status")]
public partial class Appointment
{
    [Key]
    public int Id { get; set; }

    public int PatientId { get; set; }

    public long EmployeeId { get; set; }

    public int ServiceId { get; set; }

    public DateOnly AppointmentDate { get; set; }

    public TimeOnly AppointmentTime { get; set; }

    [StringLength(20)]
    public string Status { get; set; } = null!;

    [StringLength(500)]
    public string? Notes { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    [ForeignKey("EmployeeId")]
    [InverseProperty("Appointments")]
    public virtual Employee Employee { get; set; } = null!;

    [ForeignKey("PatientId")]
    [InverseProperty("Appointments")]
    public virtual Patient Patient { get; set; } = null!;

    [ForeignKey("ServiceId")]
    [InverseProperty("Appointments")]
    public virtual Service Service { get; set; } = null!;
}
