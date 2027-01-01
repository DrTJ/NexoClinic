using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Keyless]
public partial class vw_UpcomingAppointment
{
    public long AppointmentId { get; set; }

    public long PatientId { get; set; }

    [StringLength(101)]
    public string PatientName { get; set; } = null!;

    public long EmployeeId { get; set; }

    [StringLength(101)]
    public string EmployeeName { get; set; } = null!;

    public long ServiceId { get; set; }

    [StringLength(100)]
    public string ServiceName { get; set; } = null!;

    [Column(TypeName = "datetime")]
    public DateTime StartTime { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime EndTime { get; set; }

    public int AppointmentStatusId { get; set; }

    public long RoomId { get; set; }

    [StringLength(50)]
    public string? RoomTitle { get; set; }

    public string? ClinicalNotes { get; set; }

    [StringLength(500)]
    public string? PatientNotes { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }
}
