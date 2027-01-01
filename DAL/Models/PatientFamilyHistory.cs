using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("PatientFamilyHistory", Schema = "dbo")]
[Index("IsActive", Name = "IX_PatientFamilyHistory_IsActive")]
[Index("PatientId", Name = "IX_PatientFamilyHistory_PatientId")]
[Index("PatientId", "IsActive", Name = "IX_PatientFamilyHistory_PatientId_IsActive")]
[Index("Relationship", Name = "IX_PatientFamilyHistory_Relationship")]
public partial class PatientFamilyHistory
{
    [Key]
    public int PatientFamilyHistoryId { get; set; }

    public long PatientId { get; set; }

    [StringLength(50)]
    public string Relationship { get; set; } = null!;

    [StringLength(200)]
    public string Condition { get; set; } = null!;

    [StringLength(50)]
    public string? ConditionType { get; set; }

    public int? DiagnosisAge { get; set; }

    public bool IsDeceased { get; set; }

    public int? DeceasedAge { get; set; }

    public bool IsActive { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    [ForeignKey("PatientId")]
    [InverseProperty("PatientFamilyHistories")]
    public virtual Patient Patient { get; set; } = null!;
}
