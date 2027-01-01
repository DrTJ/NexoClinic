using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("Waitlist", Schema = "dbo")]
[Index("EmployeeId", Name = "IX_Waitlist_EmployeeId")]
[Index("ExpiresAt", Name = "IX_Waitlist_ExpiresAt")]
[Index("PatientId", Name = "IX_Waitlist_PatientId")]
[Index("PreferredDateFrom", Name = "IX_Waitlist_PreferredDateFrom")]
[Index("ServiceId", Name = "IX_Waitlist_ServiceId")]
[Index("Status", "Priority", Name = "IX_Waitlist_Status_Priority", IsDescending = new[] { false, true })]
public partial class Waitlist
{
    [Key]
    public int WaitlistId { get; set; }

    public long PatientId { get; set; }

    public long ServiceId { get; set; }

    public long? EmployeeId { get; set; }

    public DateOnly? PreferredDateFrom { get; set; }

    public DateOnly? PreferredDateTo { get; set; }

    public TimeOnly? PreferredTimeFrom { get; set; }

    public TimeOnly? PreferredTimeTo { get; set; }

    public int Priority { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    [StringLength(20)]
    public string Status { get; set; } = null!;

    [Column(TypeName = "datetime")]
    public DateTime AddedAt { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? BookedAt { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? ExpiresAt { get; set; }

    public long CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    [InverseProperty("Waitlist")]
    public virtual ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    [ForeignKey("EmployeeId")]
    [InverseProperty("Waitlists")]
    public virtual Employee? Employee { get; set; }

    [ForeignKey("PatientId")]
    [InverseProperty("Waitlists")]
    public virtual Patient Patient { get; set; } = null!;

    [ForeignKey("ServiceId")]
    [InverseProperty("Waitlists")]
    public virtual Service Service { get; set; } = null!;
}
