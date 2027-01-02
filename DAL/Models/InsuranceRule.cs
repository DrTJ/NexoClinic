using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

/// <summary>
/// What one insurance pays at one clinic, as a percentage. Exactly one of the two insurances is filled in.
/// </summary>
[Table("InsuranceRules", Schema = "dbo")]
[Index(nameof(ClinicId), Name = "IX_InsuranceRules_Clinic")]
public partial class InsuranceRule : IClinicOwned
{
    [Key]
    public int InsuranceRuleId { get; set; }

    public int ClinicId { get; set; }

    public long? InsuranceId { get; set; }

    /// <summary>Supplementary insurance. It pays from what the basic insurance leaves.</summary>
    public int? ComplementaryInsuranceId { get; set; }

    /// <summary>Empty means every service without a rule of its own.</summary>
    public long? ServiceId { get; set; }

    [Column(TypeName = "decimal(5, 2)")]
    public decimal Percent { get; set; }

    public DateTime UpdatedAt { get; set; }

    public long UpdatedBy { get; set; }

    public virtual Insurance? Insurance { get; set; }

    public virtual ComplementaryInsurance? ComplementaryInsurance { get; set; }

    public virtual Service? Service { get; set; }
}
