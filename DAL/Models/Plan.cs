using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

/// <summary>What a clinic can buy. The super admin defines the plans on the website.</summary>
[Table("Plans", Schema = "dbo")]
public partial class Plan
{
    [Key]
    public int PlanId { get; set; }

    [StringLength(100)]
    public string Name { get; set; } = null!;

    [StringLength(500)]
    public string? Description { get; set; }

    /// <summary>For the whole length, in Toman like every stored amount.</summary>
    [Column(TypeName = "decimal(18, 2)")]
    public decimal Price { get; set; }

    public int Days { get; set; }

    /// <summary>Empty means no limit.</summary>
    public int? MaxServices { get; set; }

    /// <summary>Empty means no limit.</summary>
    public int? StorageMb { get; set; }

    /// <summary>Clinics only see active plans. Clinics that bought it before keep it.</summary>
    public bool IsActive { get; set; }

    public int SortOrder { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}

public enum SubscriptionKind
{
    Paid = 1,
    /// <summary>Given by the super admin without payment.</summary>
    Trial = 2
}

public enum SubscriptionStatus
{
    /// <summary>Waits for the payment.</summary>
    Pending = 1,
    Active = 2,
    Cancelled = 3
}

/// <summary>
/// One period that a clinic may use the platform. The plan's terms are copied, so changing a plan
/// never changes what a clinic has already bought.
/// </summary>
[Table("ClinicSubscriptions", Schema = "dbo")]
[Index(nameof(ClinicId), nameof(Status), nameof(EndsAt), Name = "IX_ClinicSubscriptions_Clinic")]
public partial class ClinicSubscription : IClinicOwned
{
    [Key]
    public int ClinicSubscriptionId { get; set; }

    public int ClinicId { get; set; }

    public int? PlanId { get; set; }

    [StringLength(100)]
    public string PlanName { get; set; } = null!;

    [Column(TypeName = "decimal(18, 2)")]
    public decimal Price { get; set; }

    public int Days { get; set; }

    public int? MaxServices { get; set; }

    public int? StorageMb { get; set; }

    public SubscriptionKind Kind { get; set; }

    [ConcurrencyCheck]
    public SubscriptionStatus Status { get; set; }

    /// <summary>Filled in when it becomes active.</summary>
    public DateTime? StartsAt { get; set; }

    public DateTime? EndsAt { get; set; }

    /// <summary>Empty for a trial and for a bank transfer.</summary>
    public long? OnlinePaymentId { get; set; }

    /// <summary>For a bank transfer: what the clinic wrote about it, such as the tracking number.</summary>
    [StringLength(500)]
    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }

    /// <summary>The super admin who confirmed or refused it.</summary>
    public int? DecidedBy { get; set; }

    public virtual Clinic Clinic { get; set; } = null!;

    public virtual Plan? Plan { get; set; }

    public virtual OnlinePayment? OnlinePayment { get; set; }
}

public partial class Clinic
{
    [StringLength(20)]
    public string? Phone { get; set; }
}

/// <summary>Which upgrades a PostgreSQL database has had. SQL Server uses the numbered scripts.</summary>
[Table("SchemaVersions", Schema = "dbo")]
public partial class SchemaVersion
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int Version { get; set; }

    public DateTime AppliedAt { get; set; }
}
