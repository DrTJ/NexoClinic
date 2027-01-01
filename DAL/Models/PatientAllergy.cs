using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("PatientAllergies", Schema = "dbo")]
[Index("AllergenType", Name = "IX_PatientAllergies_AllergenType")]
[Index("IsActive", Name = "IX_PatientAllergies_IsActive")]
[Index("PatientId", Name = "IX_PatientAllergies_PatientId")]
[Index("PatientId", "IsActive", Name = "IX_PatientAllergies_PatientId_IsActive")]
[Index("Severity", Name = "IX_PatientAllergies_Severity")]
public partial class PatientAllergy
{
    [Key]
    public int PatientAllergyId { get; set; }

    public long PatientId { get; set; }

    [StringLength(200)]
    public string AllergenName { get; set; } = null!;

    [StringLength(50)]
    public string? AllergenType { get; set; }

    [StringLength(20)]
    public string Severity { get; set; } = null!;

    [StringLength(500)]
    public string? Reaction { get; set; }

    public DateOnly? FirstReactionDate { get; set; }

    public DateOnly? DiagnosisDate { get; set; }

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
    [InverseProperty("PatientAllergies")]
    public virtual Patient Patient { get; set; } = null!;
}
