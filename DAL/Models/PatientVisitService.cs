using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[PrimaryKey("VisitId", "ServiceId")]
[Table("PatientVisitServices", Schema = "dbo")]
[Index("EmployeeId", Name = "IX_PatientVisitServices_EmployeeId")]
[Index("ServiceId", Name = "IX_PatientVisitServices_ServiceId")]
[Index("VisitId", Name = "IX_PatientVisitServices_VisitId")]
public partial class PatientVisitService
{
    [Key]
    public long VisitId { get; set; }

    [Key]
    public long ServiceId { get; set; }

    public long EmployeeId { get; set; }

    public string Description { get; set; } = null!;

    public long? CreatedBy { get; set; }

    public long? UpdatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    [ForeignKey("EmployeeId")]
    [InverseProperty("PatientVisitServices")]
    public virtual Employee Employee { get; set; } = null!;

    [ForeignKey("ServiceId")]
    [InverseProperty("PatientVisitServices")]
    public virtual Service Service { get; set; } = null!;

    [ForeignKey("VisitId")]
    [InverseProperty("PatientVisitServices")]
    public virtual Visit Visit { get; set; } = null!;
}
