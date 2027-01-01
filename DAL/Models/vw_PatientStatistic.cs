using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Keyless]
public partial class vw_PatientStatistic
{
    public long PatientId { get; set; }

    [StringLength(101)]
    public string PatientName { get; set; } = null!;

    public DateOnly DateOfBirth { get; set; }

    public int? Age { get; set; }

    [StringLength(50)]
    public string GenderName { get; set; } = null!;

    [StringLength(20)]
    public string Phone { get; set; } = null!;

    [StringLength(100)]
    public string Email { get; set; } = null!;

    [StringLength(100)]
    public string InsuranceTypeTitle { get; set; } = null!;

    public long? TotalVisits { get; set; }

    public long? TotalAppointments { get; set; }

    [Column(TypeName = "decimal(38, 2)")]
    public decimal? TotalSpent { get; set; }

    public long? UniqueServicesUsed { get; set; }

    public int? CompletedAppointments { get; set; }

    public int? CancelledAppointments { get; set; }

    public int? NoShowAppointments { get; set; }

    [Column(TypeName = "decimal(27, 13)")]
    public decimal? CancellationRate { get; set; }
}
