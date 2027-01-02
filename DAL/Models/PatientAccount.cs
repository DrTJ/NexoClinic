using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

/// <summary>
/// What a patient said when signing up. It proves nothing: records are only shown when the patient has confirmed a phone
/// number, and a clinic has the same person with that number. So the same identity number may be used by several accounts.
/// </summary>
[Table("PatientAccounts", Schema = "dbo")]
public partial class PatientAccount
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int UserId { get; set; }

    public IdentityType IdentityType { get; set; }

    [StringLength(20)]
    public string IdentityNumber { get; set; } = null!;

    [StringLength(50)]
    public string FirstName { get; set; } = null!;

    [StringLength(50)]
    public string LastName { get; set; } = null!;

    [StringLength(250)]
    public string Address { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
}

/// <summary>A code that was sent to a phone. The code itself is not kept.</summary>
[Table("PhoneCodes", Schema = "dbo")]
[Index(nameof(Phone), nameof(SentAt), Name = "IX_PhoneCodes_Phone_Time")]
[Index(nameof(UserId), Name = "IX_PhoneCodes_User")]
public partial class PhoneCode
{
    [Key]
    public long PhoneCodeId { get; set; }

    public int UserId { get; set; }

    [StringLength(20)]
    public string Phone { get; set; } = null!;

    public DateTime SentAt { get; set; }

    /// <summary>How often somebody has tried to enter it.</summary>
    public int Attempts { get; set; }
}

public partial class Patient
{
    /// <summary>
    /// The number that somebody in this clinic has said is the patient's own. Only its holder can open this clinic's records
    /// with a patient account. <see cref="Phone"/> is not enough: it can be a relative's, and other clinics can change it.
    /// </summary>
    [StringLength(20)]
    public string? CheckedPhone { get; set; }
}
