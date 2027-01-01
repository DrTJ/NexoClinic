using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("Departments", Schema = "dbo")]
public partial class Department
{
    [Key]
    public long DepartmentId { get; set; }

    public int ClinicBranchId { get; set; }

    [StringLength(50)]
    public string DepartmentTitle { get; set; } = null!;

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    [ForeignKey("ClinicBranchId")]
    [InverseProperty("Departments")]
    public virtual ClinicBranch ClinicBranch { get; set; } = null!;

    [InverseProperty("Department")]
    public virtual ICollection<Room> Rooms { get; set; } = new List<Room>();

    [InverseProperty("Department")]
    public virtual ICollection<Service> Services { get; set; } = new List<Service>();
}
