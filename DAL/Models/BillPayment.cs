using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[PrimaryKey("BillId", "PaymentId")]
[Table("BillPayments", Schema = "dbo")]
[Index("PaymentMethodId", Name = "IX_BillPayments_PaymentMethodId")]
public partial class BillPayment
{
    [Key]
    public long BillId { get; set; }

    [Key]
    public int PaymentId { get; set; }

    [Column(TypeName = "money")]
    public decimal TotalPaid { get; set; }

    public DateTime PaidAt { get; set; }

    public int? BankAccountId { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    public int? PaymentMethodId { get; set; }

    [StringLength(50)]
    public string ReferenceNumber { get; set; } = null!;

    [ForeignKey("BankAccountId")]
    [InverseProperty("BillPayments")]
    public virtual BankAccount? BankAccount { get; set; }

    [ForeignKey("BillId")]
    [InverseProperty("BillPayments")]
    public virtual Bill Bill { get; set; } = null!;

    [ForeignKey("PaymentMethodId")]
    [InverseProperty("BillPayments")]
    public virtual PaymentMethod? PaymentMethod { get; set; }
}
