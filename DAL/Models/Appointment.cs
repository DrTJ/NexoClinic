using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("Appointments", Schema = "dbo")]
[Index("ClinicBranchId", "StartTime", Name = "IX_Appointments_ClinicBranch_Date")]
[Index("EmployeeId", Name = "IX_Appointments_EmployeeId")]
[Index("EmployeeId", "StartTime", Name = "IX_Appointments_Employee_StartTime")]
[Index("NoShowReasonId", Name = "IX_Appointments_NoShowReasonId")]
[Index("RecurrenceParentId", Name = "IX_Appointments_RecurrenceParentId")]
[Index("ReminderSent", Name = "IX_Appointments_ReminderSent")]
[Index("RoomId", Name = "IX_Appointments_RoomId")]
[Index("AppointmentStatusId", "StartTime", "RoomId", Name = "IX_Appointments_Status_Date_Room")]
[Index("WaitlistId", Name = "IX_Appointments_WaitlistId")]
public partial class Appointment
{
    [Key]
    public long AppointmentId { get; set; }

    public long RoomId { get; set; }

    public long ServiceId { get; set; }

    public long PatientId { get; set; }

    public long EmployeeId { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime StartTime { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime EndTime { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? CheckInTime { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? CheckOutTime { get; set; }

    public int AppointmentStatusId { get; set; }

    public string? ClinicalNotes { get; set; }

    public string? TreatmentNotes { get; set; }

    [StringLength(500)]
    public string? PatientNotes { get; set; }

    [StringLength(500)]
    public string? CancellationReason { get; set; }

    public bool ReminderSent { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? ReminderSentAt { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    public int? NoShowReasonId { get; set; }

    public long? RecurrenceParentId { get; set; }

    public int? WaitlistId { get; set; }

    public int ClinicBranchId { get; set; }

    [InverseProperty("BaseAppointment")]
    public virtual ICollection<AppointmentRecurrence> AppointmentRecurrences { get; set; } = new List<AppointmentRecurrence>();

    [ForeignKey("AppointmentStatusId")]
    [InverseProperty("Appointments")]
    public virtual AppointmentStatus AppointmentStatus { get; set; } = null!;

    [InverseProperty("Appointment")]
    public virtual ICollection<Bill> Bills { get; set; } = new List<Bill>();

    [ForeignKey("EmployeeId")]
    [InverseProperty("Appointments")]
    public virtual Employee Employee { get; set; } = null!;

    [InverseProperty("RecurrenceParent")]
    public virtual ICollection<Appointment> InverseRecurrenceParent { get; set; } = new List<Appointment>();

    [ForeignKey("NoShowReasonId")]
    [InverseProperty("Appointments")]
    public virtual NoShowReason? NoShowReason { get; set; }

    [InverseProperty("Appointment")]
    public virtual ICollection<NotificationLog> NotificationLogs { get; set; } = new List<NotificationLog>();

    [ForeignKey("PatientId")]
    [InverseProperty("Appointments")]
    public virtual Patient Patient { get; set; } = null!;

    [ForeignKey("RecurrenceParentId")]
    [InverseProperty("InverseRecurrenceParent")]
    public virtual Appointment? RecurrenceParent { get; set; }

    [ForeignKey("RoomId")]
    [InverseProperty("Appointments")]
    public virtual Room Room { get; set; } = null!;

    [ForeignKey("ServiceId")]
    [InverseProperty("Appointments")]
    public virtual Service Service { get; set; } = null!;

    [InverseProperty("Appointment")]
    public virtual Visit? Visit { get; set; }

    [ForeignKey("WaitlistId")]
    [InverseProperty("Appointments")]
    public virtual Waitlist? Waitlist { get; set; }
}
