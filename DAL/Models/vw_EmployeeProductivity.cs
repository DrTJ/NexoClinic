using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Keyless]
public partial class vw_EmployeeProductivity
{
    public long EmployeeId { get; set; }

    [StringLength(101)]
    public string EmployeeName { get; set; } = null!;

    [StringLength(100)]
    public string Specialization { get; set; } = null!;

    [StringLength(50)]
    public string PositionTitle { get; set; } = null!;

    public DateOnly? Date { get; set; }

    public int? Year { get; set; }

    public int? Month { get; set; }

    public long? TotalAppointments { get; set; }

    public int? CompletedAppointments { get; set; }

    public int? NoShows { get; set; }

    [Column(TypeName = "decimal(38, 2)")]
    public decimal? ServiceRevenue { get; set; }

    [Column(TypeName = "decimal(38, 2)")]
    public decimal? BillRevenue { get; set; }

    [Column(TypeName = "numeric(1, 1)")]
    public decimal AverageRating { get; set; }
}
