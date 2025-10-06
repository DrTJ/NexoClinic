using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("Bills", Schema = "dbo")]
public partial class Bill
{
    [Key]
    public long Id { get; set; }

    public int PatientId { get; set; }

    public int? ServiceId { get; set; }

    [StringLength(10)]
    public string TotalCost { get; set; } = null!;

    [StringLength(500)]
    public string Notes { get; set; } = null!;

    public bool IsPaid { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    [InverseProperty("Bill")]
    public virtual ICollection<BillPayment> BillPayments { get; set; } = new List<BillPayment>();

    [ForeignKey("PatientId")]
    [InverseProperty("Bills")]
    public virtual Patient Patient { get; set; } = null!;

    [ForeignKey("ServiceId")]
    [InverseProperty("Bills")]
    public virtual Service? Service { get; set; }
}
