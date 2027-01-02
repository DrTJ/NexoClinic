using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

/// <summary>A price that replaces a service's standard price for one clinic, one patient, or both.</summary>
[Table("ServicePrices", Schema = "dbo")]
[Index("PatientId", Name = "IX_ServicePrices_PatientId")]
public partial class ServicePrice
{
    [Key]
    public int ServicePriceId { get; set; }

    public long ServiceId { get; set; }

    /// <summary>Empty means every clinic.</summary>
    public int? ClinicId { get; set; }

    /// <summary>Empty means every patient.</summary>
    public long? PatientId { get; set; }

    /// <summary>Stored in Toman, like every amount.</summary>
    [Column(TypeName = "decimal(18, 2)")]
    public decimal Price { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    [ForeignKey("ServiceId")]
    public virtual Service Service { get; set; } = null!;

    [ForeignKey("ClinicId")]
    public virtual Clinic? Clinic { get; set; }

    [ForeignKey("PatientId")]
    public virtual Patient? Patient { get; set; }
}
