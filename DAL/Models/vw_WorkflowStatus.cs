using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Keyless]
public partial class vw_WorkflowStatus
{
    public long AppointmentId { get; set; }

    public long PatientId { get; set; }

    public long ServiceId { get; set; }

    public long EmployeeId { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime StartTime { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime EndTime { get; set; }

    public int AppointmentStatusId { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? CheckInTime { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? CheckOutTime { get; set; }

    public long? VisitId { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? VisitDateTime { get; set; }

    public string? VisitDescription { get; set; }

    [StringLength(20)]
    public string? VisitStatus { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? ActualStartTime { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? ActualEndTime { get; set; }

    public int? VisitDuration { get; set; }

    public long? BillId { get; set; }

    [StringLength(50)]
    public string? BillNumber { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal? TotalCost { get; set; }

    public bool? IsPaid { get; set; }

    public int? BillStatusId { get; set; }

    [StringLength(20)]
    public string? WorkflowSource { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? GeneratedAt { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string WorkflowStatus { get; set; } = null!;

    public int? DaysSinceAppointment { get; set; }
}
