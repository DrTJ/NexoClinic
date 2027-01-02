using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

public enum GatewayKind
{
    Payment = 1,
    Sms = 2
}

/// <summary>
/// The platform's account at a payment or SMS company. At most one of each kind is active.
/// When none is, that feature is switched off.
/// </summary>
[Table("GatewaySettings", Schema = "dbo")]
[Index(nameof(Kind), nameof(Provider), IsUnique = true, Name = "UQ_GatewaySettings_Provider")]
public partial class GatewaySetting
{
    [Key]
    public int GatewaySettingId { get; set; }

    public GatewayKind Kind { get; set; }

    [StringLength(30)]
    public string Provider { get; set; } = null!;

    /// <summary>The account's key, encrypted. Left out of the audit log.</summary>
    [JsonIgnore]
    public string Secret { get; set; } = null!;

    /// <summary>The line that SMS messages are sent from.</summary>
    [StringLength(30)]
    public string? Sender { get; set; }

    /// <summary>Use the company's test environment. No real money moves, so it cannot be active.</summary>
    public bool TestMode { get; set; }

    public bool IsActive { get; set; }

    public DateTime UpdatedAt { get; set; }

    public int UpdatedBy { get; set; }
}

/// <summary>A text or value that the super admin sets for the whole platform.</summary>
[Table("PlatformSettings", Schema = "dbo")]
public partial class PlatformSetting
{
    public const string BankTransferInstructions = "BankTransferInstructions";

    [Key]
    [StringLength(50)]
    public string Name { get; set; } = null!;

    [StringLength(2000)]
    public string Value { get; set; } = "";
}

public enum OnlinePaymentStatus
{
    Started = 1,
    Paid = 2,
    NotPaid = 3
}

/// <summary>One attempt to pay the platform online.</summary>
[Table("OnlinePayments", Schema = "dbo")]
[Index(nameof(Provider), nameof(Reference), Name = "IX_OnlinePayments_Reference")]
public partial class OnlinePayment
{
    [Key]
    public long OnlinePaymentId { get; set; }

    [StringLength(200)]
    public string Description { get; set; } = null!;

    /// <summary>In Toman, like every stored amount.</summary>
    [Column(TypeName = "decimal(18, 2)")]
    public decimal Amount { get; set; }

    [StringLength(30)]
    public string Provider { get; set; } = null!;

    public bool TestMode { get; set; }

    /// <summary>The company's number for this payment.</summary>
    [StringLength(100)]
    public string? Reference { get; set; }

    /// <summary>The tracking number that the payer also gets.</summary>
    [StringLength(100)]
    public string? Receipt { get; set; }

    // Two answers for the same payment at once must not both count.
    [ConcurrencyCheck]
    public OnlinePaymentStatus Status { get; set; }

    [StringLength(300)]
    public string? Error { get; set; }

    public DateTime CreatedAt { get; set; }

    public int CreatedBy { get; set; }

    public DateTime? PaidAt { get; set; }
}
