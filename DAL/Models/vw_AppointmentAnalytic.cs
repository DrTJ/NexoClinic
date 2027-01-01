using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Keyless]
public partial class vw_AppointmentAnalytic
{
    public DateOnly? Date { get; set; }

    public int? Year { get; set; }

    public int? Month { get; set; }

    public long? TotalAppointments { get; set; }

    public int? CompletedAppointments { get; set; }

    public int? CancelledAppointments { get; set; }

    public int? NoShowAppointments { get; set; }

    public int? ScheduledAppointments { get; set; }

    public long ServiceId { get; set; }

    [StringLength(100)]
    public string ServiceName { get; set; } = null!;

    [Column(TypeName = "decimal(10, 2)")]
    public decimal ServicePrice { get; set; }

    public long PractitionerId { get; set; }

    [StringLength(101)]
    public string PractitionerName { get; set; } = null!;

    public long RoomId { get; set; }

    [StringLength(50)]
    public string RoomTitle { get; set; } = null!;

    public int? MalePatients { get; set; }

    public int? FemalePatients { get; set; }
}
