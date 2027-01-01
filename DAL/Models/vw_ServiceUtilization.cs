using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Keyless]
public partial class vw_ServiceUtilization
{
    public long ServiceId { get; set; }

    [StringLength(100)]
    public string ServiceName { get; set; } = null!;

    [StringLength(50)]
    public string? DepartmentTitle { get; set; }

    public int? AppointmentsThisMonth { get; set; }

    public int? AppointmentsLastMonth { get; set; }

    public int? AppointmentsThisYear { get; set; }

    public int? AverageMonthlyAppointments { get; set; }
}
