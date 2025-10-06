using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("Positions", Schema = "dbo")]
public partial class Position
{
    [Key]
    public int Id { get; set; }

    public int ClinicId { get; set; }

    [StringLength(50)]
    public string PositionTitle { get; set; } = null!;

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    [ForeignKey("ClinicId")]
    [InverseProperty("Positions")]
    public virtual Clinic Clinic { get; set; } = null!;

    [InverseProperty("Position")]
    public virtual ICollection<EmployeePosition> EmployeePositions { get; set; } = new List<EmployeePosition>();

    [InverseProperty("MainPosition")]
    public virtual ICollection<Employee> Employees { get; set; } = new List<Employee>();
}
