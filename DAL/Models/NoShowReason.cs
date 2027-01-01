using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("NoShowReasons", Schema = "dbo")]
[Index("ReasonName", Name = "UQ_NoShowReasons_ReasonName", IsUnique = true)]
public partial class NoShowReason
{
    [Key]
    public int NoShowReasonId { get; set; }

    [StringLength(100)]
    public string ReasonName { get; set; } = null!;

    [StringLength(500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    [InverseProperty("NoShowReason")]
    public virtual ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
