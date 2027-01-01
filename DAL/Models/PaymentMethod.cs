using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("PaymentMethods", Schema = "dbo")]
[Index("MethodName", Name = "UQ_PaymentMethods_MethodName", IsUnique = true)]
public partial class PaymentMethod
{
    [Key]
    public int PaymentMethodId { get; set; }

    [StringLength(50)]
    public string MethodName { get; set; } = null!;

    [StringLength(200)]
    public string? Description { get; set; }

    public bool IsActive { get; set; }

    public bool RequiresBankAccount { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    [InverseProperty("PaymentMethod")]
    public virtual ICollection<BillPayment> BillPayments { get; set; } = new List<BillPayment>();

    [InverseProperty("PaymentMethod")]
    public virtual ICollection<Bill> Bills { get; set; } = new List<Bill>();
}
