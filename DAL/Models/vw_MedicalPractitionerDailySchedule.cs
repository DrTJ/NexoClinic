using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Keyless]
public partial class vw_MedicalPractitionerDailySchedule
{
    public long EmployeeId { get; set; }

    [StringLength(101)]
    public string MedicalPractitionerName { get; set; } = null!;

    [StringLength(100)]
    public string Specialization { get; set; } = null!;

    public DateOnly AppointmentDate { get; set; }

    public TimeOnly AppointmentStartTime { get; set; }

    public TimeOnly AppointmentEndTime { get; set; }

    [StringLength(101)]
    public string PatientName { get; set; } = null!;

    [StringLength(20)]
    public string PatientPhone { get; set; } = null!;

    [StringLength(100)]
    public string ServiceName { get; set; } = null!;

    [StringLength(20)]
    public string Status { get; set; } = null!;

    [StringLength(500)]
    public string? ChiefComplaint { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? CheckInTime { get; set; }

    [StringLength(12)]
    [Unicode(false)]
    public string CurrentStatus { get; set; } = null!;
}
