using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("PatientMedications", Schema = "dbo")]
[Index("EndDate", Name = "IX_PatientMedications_EndDate")]
[Index("IsActive", Name = "IX_PatientMedications_IsActive")]
[Index("PatientId", Name = "IX_PatientMedications_PatientId")]
[Index("PatientId", "IsActive", Name = "IX_PatientMedications_PatientId_IsActive")]
[Index("StartDate", Name = "IX_PatientMedications_StartDate")]
public partial class PatientMedication
{
    [Key]
    public int PatientMedicationId { get; set; }

    public long PatientId { get; set; }

    [StringLength(200)]
    public string MedicationName { get; set; } = null!;

    [StringLength(200)]
    public string? GenericName { get; set; }

    [StringLength(100)]
    public string? Dosage { get; set; }

    [StringLength(100)]
    public string? Frequency { get; set; }

    [StringLength(50)]
    public string? Route { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public bool IsActive { get; set; }

    [StringLength(200)]
    public string? PrescribedBy { get; set; }

    [StringLength(500)]
    public string? Indication { get; set; }

    [StringLength(500)]
    public string? SideEffects { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    [ForeignKey("PatientId")]
    [InverseProperty("PatientMedications")]
    public virtual Patient Patient { get; set; } = null!;
}
