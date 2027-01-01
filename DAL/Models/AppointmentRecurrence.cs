using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("AppointmentRecurrences", Schema = "dbo")]
[Index("BaseAppointmentId", Name = "IX_AppointmentRecurrences_BaseAppointmentId")]
[Index("IsActive", Name = "IX_AppointmentRecurrences_IsActive")]
public partial class AppointmentRecurrence
{
    [Key]
    public int AppointmentRecurrenceId { get; set; }

    public long BaseAppointmentId { get; set; }

    [StringLength(50)]
    public string RecurrencePattern { get; set; } = null!;

    public int Interval { get; set; }

    [StringLength(50)]
    public string? DaysOfWeek { get; set; }

    public DateOnly? EndDate { get; set; }

    public int? Occurrences { get; set; }

    public bool IsActive { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    [ForeignKey("BaseAppointmentId")]
    [InverseProperty("AppointmentRecurrences")]
    public virtual Appointment BaseAppointment { get; set; } = null!;
}
