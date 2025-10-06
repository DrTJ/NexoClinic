using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[PrimaryKey("EmployeeId", "PositionId")]
[Table("EmployeePositions", Schema = "dbo")]
public partial class EmployeePosition
{
    [Key]
    public long EmployeeId { get; set; }

    [Key]
    public int PositionId { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    [StringLength(500)]
    public string Notes { get; set; } = null!;

    [Column(TypeName = "money")]
    public decimal Salary { get; set; }

    public bool IsActive { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    [ForeignKey("EmployeeId")]
    [InverseProperty("EmployeePositions")]
    public virtual Employee Employee { get; set; } = null!;

    [ForeignKey("PositionId")]
    [InverseProperty("EmployeePositions")]
    public virtual Position Position { get; set; } = null!;
}
