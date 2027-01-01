using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("SalaryPayments", Schema = "dbo")]
public partial class SalaryPayment
{
    [Key]
    public long SalaryPaymentId { get; set; }

    public int ClinicId { get; set; }

    public long EmployeeId { get; set; }

    public int BankAccountId { get; set; }

    [Column(TypeName = "money")]
    public decimal TotalPaid { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    public DateTime PaidAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    [ForeignKey("BankAccountId")]
    [InverseProperty("SalaryPayments")]
    public virtual BankAccount BankAccount { get; set; } = null!;

    [ForeignKey("ClinicId")]
    [InverseProperty("SalaryPayments")]
    public virtual Clinic Clinic { get; set; } = null!;

    [ForeignKey("EmployeeId")]
    [InverseProperty("SalaryPayments")]
    public virtual Employee Employee { get; set; } = null!;
}
