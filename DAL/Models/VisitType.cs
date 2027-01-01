using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("VisitTypes", Schema = "dbo")]
[Index("TypeName", Name = "UQ_VisitTypes_TypeName", IsUnique = true)]
public partial class VisitType
{
    [Key]
    public int VisitTypeId { get; set; }

    [StringLength(50)]
    public string TypeName { get; set; } = null!;

    [StringLength(200)]
    public string? Description { get; set; }

    public bool IsActive { get; set; }

    public int? DefaultDuration { get; set; }

    public bool RequiresAppointment { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    [InverseProperty("VisitType")]
    public virtual ICollection<Visit> Visits { get; set; } = new List<Visit>();
}
