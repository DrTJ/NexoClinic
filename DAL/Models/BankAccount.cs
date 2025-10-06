using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("BankAccounts", Schema = "dbo")]
public partial class BankAccount
{
    [Key]
    public int Id { get; set; }

    [StringLength(100)]
    public string? BankAccountTitle { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    [InverseProperty("BankAccount")]
    public virtual ICollection<BillPayment> BillPayments { get; set; } = new List<BillPayment>();

    [InverseProperty("BankAccount")]
    public virtual ICollection<SalaryPayment> SalaryPayments { get; set; } = new List<SalaryPayment>();
}
