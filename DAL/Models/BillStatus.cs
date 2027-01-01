using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("BillStatuses", Schema = "dbo")]
[Index("StatusName", Name = "UQ_BillStatuses_StatusName", IsUnique = true)]
public partial class BillStatus
{
    [Key]
    public int BillStatusId { get; set; }

    [StringLength(50)]
    public string StatusName { get; set; } = null!;

    [StringLength(200)]
    public string? Description { get; set; }

    public bool IsActive { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    [InverseProperty("BillStatus")]
    public virtual ICollection<Bill> Bills { get; set; } = new List<Bill>();
}
