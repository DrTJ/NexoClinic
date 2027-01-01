using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("Bills", Schema = "dbo")]
[Index("AppointmentId", Name = "IX_Bills_AppointmentId")]
[Index("BillNumber", Name = "IX_Bills_BillNumber")]
[Index("BillStatusId", Name = "IX_Bills_BillStatusId")]
[Index("ClinicBranchId", "BillStatusId", "CreatedAt", Name = "IX_Bills_ClinicBranch_Status_Date")]
[Index("DueDate", Name = "IX_Bills_DueDate")]
[Index("GeneratedAt", Name = "IX_Bills_GeneratedAt")]
[Index("IsPaid", "DueDate", Name = "IX_Bills_IsPaid_DueDate")]
[Index("PaymentMethodId", Name = "IX_Bills_PaymentMethodId")]
[Index("VisitId", Name = "IX_Bills_VisitId")]
[Index("WorkflowSource", Name = "IX_Bills_WorkflowSource")]
[Index("PatientId", "VisitId", "AppointmentId", "WorkflowSource", Name = "IX_Bills_Workflow_Patient")]
public partial class Bill
{
    [Key]
    public long Id { get; set; }

    public long PatientId { get; set; }

    public long? ServiceId { get; set; }

    [StringLength(500)]
    public string Notes { get; set; } = null!;

    public bool IsPaid { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal TotalCost { get; set; }

    public int BillStatusId { get; set; }

    [StringLength(50)]
    public string? BillNumber { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? DueDate { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal InsuranceCoverageAmount { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal PatientPayAmount { get; set; }

    public int? PaymentMethodId { get; set; }

    public long? VisitId { get; set; }

    public long? AppointmentId { get; set; }

    [StringLength(20)]
    public string? WorkflowSource { get; set; }

    public long? GeneratedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? GeneratedAt { get; set; }

    public int ClinicBranchId { get; set; }

    [ForeignKey("AppointmentId")]
    [InverseProperty("Bills")]
    public virtual Appointment? Appointment { get; set; }

    [InverseProperty("Bill")]
    public virtual ICollection<BillPayment> BillPayments { get; set; } = new List<BillPayment>();

    [ForeignKey("BillStatusId")]
    [InverseProperty("Bills")]
    public virtual BillStatus BillStatus { get; set; } = null!;

    [ForeignKey("PatientId")]
    [InverseProperty("Bills")]
    public virtual Patient Patient { get; set; } = null!;

    [ForeignKey("PaymentMethodId")]
    [InverseProperty("Bills")]
    public virtual PaymentMethod? PaymentMethod { get; set; }

    [ForeignKey("ServiceId")]
    [InverseProperty("Bills")]
    public virtual Service? Service { get; set; }

    [ForeignKey("VisitId")]
    [InverseProperty("Bills")]
    public virtual Visit? Visit { get; set; }
}
