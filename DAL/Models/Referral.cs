using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

public enum ReferralStatus
{
    /// <summary>Waits for the answer of the receiving clinic.</summary>
    Sent = 1,
    Accepted = 2,
    Declined = 3,
    /// <summary>The sender took it back. The receiving clinic cannot open it any more.</summary>
    Withdrawn = 4
}

/// <summary>A patient whom one clinic sends to another, with documents. Only these two clinics can see it.</summary>
[Table("Referrals", Schema = "dbo")]
[Index(nameof(FromClinicId), nameof(ChangedAt), Name = "IX_Referrals_From")]
[Index(nameof(ToClinicId), nameof(ChangedAt), Name = "IX_Referrals_To")]
[Index(nameof(PatientId), Name = "IX_Referrals_Patient")]
[Index(nameof(ReceivedPatientId), Name = "IX_Referrals_ReceivedPatient")]
public partial class Referral
{
    [Key]
    public long ReferralId { get; set; }

    public int FromClinicId { get; set; }

    public int ToClinicId { get; set; }

    /// <summary>The practitioner it is meant for, if the sender named one.</summary>
    [StringLength(110)]
    public string? ForWhom { get; set; }

    /// <summary>The patient in the sender's records.</summary>
    public long PatientId { get; set; }

    /// <summary>The same patient in the receiver's records, after it has accepted.</summary>
    public long? ReceivedPatientId { get; set; }

    // Two people may answer at the same time, and only the first counts.
    [ConcurrencyCheck]
    public ReferralStatus Status { get; set; }

    /// <summary>The sender has confirmed that the patient knows about it and agrees.</summary>
    public bool PatientAgreed { get; set; }

    public DateTime SentAt { get; set; }

    /// <summary>The last message or answer. A clinic that looked before this has something new.</summary>
    public DateTime ChangedAt { get; set; }

    public DateTime? FromSeenAt { get; set; }

    public DateTime? ToSeenAt { get; set; }

    public virtual ICollection<ReferralEntry> Entries { get; set; } = new List<ReferralEntry>();
}

public enum ReferralEntryKind
{
    Sent = 1,
    Message = 2,
    Accepted = 3,
    Declined = 4,
    Withdrawn = 5,
    /// <summary>Somebody in the receiving clinic opened it for the first time.</summary>
    Opened = 6,
    /// <summary>Somebody opened a document of the other clinic.</summary>
    FileOpened = 7
}

/// <summary>Everything that happened to a referral, in order. Both clinics see it.</summary>
[Table("ReferralEntries", Schema = "dbo")]
[Index(nameof(ReferralId), Name = "IX_ReferralEntries_Referral")]
public partial class ReferralEntry
{
    [Key]
    public long ReferralEntryId { get; set; }

    public long ReferralId { get; set; }

    public ReferralEntryKind Kind { get; set; }

    /// <summary>The clinic of the person who did it.</summary>
    public int ClinicId { get; set; }

    public int UserId { get; set; }

    [StringLength(110)]
    public string UserName { get; set; } = null!;

    [StringLength(4000)]
    public string? Text { get; set; }

    public DateTime CreatedAt { get; set; }

    [ForeignKey(nameof(ReferralId))]
    public virtual Referral Referral { get; set; } = null!;

    public virtual ICollection<ReferralFile> Files { get; set; } = new List<ReferralFile>();
}

/// <summary>
/// A document that was sent along. It stays where it is, in the records of the clinic that sent it, and stays readable here
/// when that clinic deletes it later.
/// </summary>
[Table("ReferralFiles", Schema = "dbo")]
[Index(nameof(ReferralEntryId), Name = "IX_ReferralFiles_Entry")]
[Index(nameof(PatientDocumentId), Name = "IX_ReferralFiles_Document")]
[Index(nameof(ReceivedDocumentId), Name = "IX_ReferralFiles_ReceivedDocument")]
public partial class ReferralFile
{
    [Key]
    public long ReferralFileId { get; set; }

    public long ReferralEntryId { get; set; }

    public long PatientDocumentId { get; set; }

    /// <summary>The same document in the records of the other clinic, after it was added there.</summary>
    [ConcurrencyCheck]
    public long? ReceivedDocumentId { get; set; }

    [ForeignKey(nameof(ReferralEntryId))]
    public virtual ReferralEntry Entry { get; set; } = null!;
}

public partial class Clinic
{
    /// <summary>Whether this clinic is in the list that other clinics send patients and documents to.</summary>
    public bool AcceptsReferrals { get; set; } = true;
}
