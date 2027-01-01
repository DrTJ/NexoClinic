using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Keyless]
public partial class vw_AvailableSlotsSummary
{
    public long SlotId { get; set; }

    public DateOnly SlotDate { get; set; }

    public TimeOnly SlotStartTime { get; set; }

    public TimeOnly SlotEndTime { get; set; }

    public int TotalCapacity { get; set; }

    public int AvailableCapacity { get; set; }

    [StringLength(100)]
    public string ServiceName { get; set; } = null!;

    public int ServiceDuration { get; set; }

    [Column(TypeName = "decimal(10, 2)")]
    public decimal ServicePrice { get; set; }

    [StringLength(101)]
    public string? MedicalPractitionerName { get; set; }

    [StringLength(100)]
    public string? MedicalPractitionerSpecialization { get; set; }

    [StringLength(7)]
    [Unicode(false)]
    public string SlotStatus { get; set; } = null!;
}
