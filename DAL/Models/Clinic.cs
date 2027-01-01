using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("Clinics", Schema = "dbo")]
public partial class Clinic
{
    [Key]
    public int ClinicId { get; set; }

    [StringLength(200)]
    public string ClinicTitle { get; set; } = null!;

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

    [InverseProperty("Clinic")]
    public virtual ICollection<ClinicBranch> ClinicBranches { get; set; } = new List<ClinicBranch>();

    [InverseProperty("Clinic")]
    public virtual ICollection<Position> Positions { get; set; } = new List<Position>();

    [InverseProperty("Clinic")]
    public virtual ICollection<SalaryPayment> SalaryPayments { get; set; } = new List<SalaryPayment>();
}
