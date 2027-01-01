using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("RecurringAvailability", Schema = "dbo")]
public partial class RecurringAvailability
{
    [Key]
    public long TemplateId { get; set; }

    public long ServiceId { get; set; }

    public long? EmployeeId { get; set; }

    public int DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public int TotalCapacity { get; set; }

    public bool IsActive { get; set; }

    public DateOnly EffectiveFromDate { get; set; }

    public DateOnly? EffectiveToDate { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    [ForeignKey("EmployeeId")]
    [InverseProperty("RecurringAvailabilities")]
    public virtual Employee? Employee { get; set; }

    [ForeignKey("ServiceId")]
    [InverseProperty("RecurringAvailabilities")]
    public virtual Service Service { get; set; } = null!;
}
