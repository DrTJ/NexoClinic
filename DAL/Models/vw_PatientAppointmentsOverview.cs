using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Keyless]
public partial class vw_PatientAppointmentsOverview
{
    public long AppointmentId { get; set; }

    public long PatientId { get; set; }

    [StringLength(101)]
    public string PatientName { get; set; } = null!;

    [StringLength(20)]
    public string PatientPhone { get; set; } = null!;

    [StringLength(100)]
    public string PatientEmail { get; set; } = null!;

    public DateOnly AppointmentDate { get; set; }

    public TimeOnly AppointmentStartTime { get; set; }

    public TimeOnly AppointmentEndTime { get; set; }

    [StringLength(100)]
    public string ServiceName { get; set; } = null!;

    [StringLength(101)]
    public string MedicalPractitionerName { get; set; } = null!;

    [StringLength(100)]
    public string MedicalPractitionerSpecialization { get; set; } = null!;

    [StringLength(20)]
    public string Status { get; set; } = null!;

    public bool IsFirstVisit { get; set; }

    [StringLength(500)]
    public string? ChiefComplaint { get; set; }

    public bool ReminderSent { get; set; }

    [StringLength(20)]
    public string AppointmentStatus { get; set; } = null!;
}
