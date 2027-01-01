using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("ClinicBranches", Schema = "dbo")]
public partial class ClinicBranch
{
    [Key]
    public int ClinicBranchId { get; set; }

    public int ClinicId { get; set; }

    [StringLength(200)]
    public string BranchTitle { get; set; } = null!;

    [StringLength(200)]
    public string? Address { get; set; }

    [StringLength(50)]
    public string? Ciity { get; set; }

    [StringLength(50)]
    public string? State { get; set; }

    [StringLength(10)]
    public string? ZipCode { get; set; }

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

    [ForeignKey("ClinicId")]
    [InverseProperty("ClinicBranches")]
    public virtual Clinic Clinic { get; set; } = null!;

    [InverseProperty("ClinicBranch")]
    public virtual ICollection<Department> Departments { get; set; } = new List<Department>();
}
