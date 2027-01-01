using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Keyless]
public partial class vw_FinancialSummary
{
    public DateOnly? Date { get; set; }

    public int? Year { get; set; }

    public int? Month { get; set; }

    [Column(TypeName = "decimal(38, 2)")]
    public decimal? TotalRevenue { get; set; }

    [Column(TypeName = "decimal(38, 2)")]
    public decimal? TotalInsuranceCoverage { get; set; }

    [Column(TypeName = "decimal(38, 2)")]
    public decimal? TotalPatientPayments { get; set; }

    public long? TotalBills { get; set; }

    public int? PaidBills { get; set; }

    public int? PartialBills { get; set; }

    public int? PendingBills { get; set; }

    public int? CancelledBills { get; set; }

    [Column(TypeName = "decimal(38, 4)")]
    public decimal? OutstandingAmount { get; set; }

    [Column(TypeName = "money")]
    public decimal? CashPayments { get; set; }

    [Column(TypeName = "money")]
    public decimal? CardPayments { get; set; }

    [Column(TypeName = "money")]
    public decimal? BankTransferPayments { get; set; }

    [Column(TypeName = "money")]
    public decimal? InsurancePayments { get; set; }
}
