using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("ComplementaryInsurances", Schema = "dbo")]
[Index("IsActive", Name = "IX_ComplementaryInsurances_IsActive")]
public partial class ComplementaryInsurance
{
    [Key]
    public int ComplementaryInsuranceId { get; set; }

    [StringLength(200)]
    public string InsuranceName { get; set; } = null!;

    [StringLength(50)]
    public string? InsuranceCode { get; set; }

    [StringLength(20)]
    public string? ContactPhone { get; set; }

    [StringLength(100)]
    public string? ContactEmail { get; set; }

    [StringLength(500)]
    public string? Address { get; set; }

    [StringLength(200)]
    public string? Website { get; set; }

    public bool IsActive { get; set; }

    public string? Notes { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    public bool IsDeleted { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? DeletedAt { get; set; }

    public long? DeletedBy { get; set; }

    [InverseProperty("ComplementaryInsurance")]
    public virtual ICollection<Patient> Patients { get; set; } = new List<Patient>();
}
