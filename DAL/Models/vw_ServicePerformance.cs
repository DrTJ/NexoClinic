using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Keyless]
public partial class vw_ServicePerformance
{
    public long ServiceId { get; set; }

    [StringLength(100)]
    public string ServiceName { get; set; } = null!;

    [StringLength(500)]
    public string Description { get; set; } = null!;

    [Column(TypeName = "decimal(10, 2)")]
    public decimal Price { get; set; }

    public int Duration { get; set; }

    public bool IsActive { get; set; }

    public DateOnly? Date { get; set; }

    public int? Year { get; set; }

    public int? Month { get; set; }

    public long? TotalAppointments { get; set; }

    public int? CompletedAppointments { get; set; }

    public int? CancelledAppointments { get; set; }

    public long? TotalServicesPerformed { get; set; }

    [Column(TypeName = "decimal(38, 2)")]
    public decimal? PotentialRevenue { get; set; }

    [Column(TypeName = "decimal(38, 2)")]
    public decimal? ActualRevenue { get; set; }

    public int? MalePatients { get; set; }

    public int? FemalePatients { get; set; }

    [Column(TypeName = "decimal(27, 13)")]
    public decimal? CancellationRate { get; set; }
}
