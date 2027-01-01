using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Keyless]
public partial class vw_ActiveWaitlist
{
    public int WaitlistId { get; set; }

    public long PatientId { get; set; }

    [StringLength(101)]
    public string PatientName { get; set; } = null!;

    [StringLength(20)]
    public string PatientPhone { get; set; } = null!;

    public long ServiceId { get; set; }

    [StringLength(100)]
    public string ServiceName { get; set; } = null!;

    public long? EmployeeId { get; set; }

    [StringLength(101)]
    public string? PreferredEmployeeName { get; set; }

    public int Priority { get; set; }

    [StringLength(6)]
    [Unicode(false)]
    public string? PriorityText { get; set; }

    public DateOnly? PreferredDateFrom { get; set; }

    public DateOnly? PreferredDateTo { get; set; }

    public TimeOnly? PreferredTimeFrom { get; set; }

    public TimeOnly? PreferredTimeTo { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime AddedAt { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? ExpiresAt { get; set; }

    public int? DaysWaiting { get; set; }
}
