using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RoyaClinic.DAL.Models;

/// <summary>
/// The money the clinic works in from a given moment. Amounts in the database are always kept
/// in the first currency (Toman) and converted when they are shown or entered.
/// </summary>
[Table("Currencies", Schema = "dbo")]
public partial class Currency
{
    [Key]
    public int CurrencyId { get; set; }

    [StringLength(50)]
    public string Title { get; set; } = null!;

    /// <summary>How many Toman one unit of this currency is worth.</summary>
    [Column(TypeName = "decimal(28, 10)")]
    public decimal ValueInToman { get; set; }

    public int DecimalPlaces { get; set; }

    /// <summary>When this currency takes effect (UTC).</summary>
    public DateTime StartsAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }
}
