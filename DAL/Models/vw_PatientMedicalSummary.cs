using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Keyless]
public partial class vw_PatientMedicalSummary
{
    public long PatientId { get; set; }

    [StringLength(101)]
    public string PatientName { get; set; } = null!;

    public DateOnly DateOfBirth { get; set; }

    public int? ActiveAllergyCount { get; set; }

    public int? CurrentMedicationCount { get; set; }

    public int? FamilyHistoryCount { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? LastVisitDate { get; set; }

    public int? TotalVisits { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? NextAppointmentDate { get; set; }
}
