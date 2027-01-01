using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("PatientNotificationPreferences", Schema = "dbo")]
[Index("PatientId", Name = "IX_PatientNotificationPreferences_PatientId", IsUnique = true)]
public partial class PatientNotificationPreference
{
    [Key]
    public long PreferenceId { get; set; }

    public long PatientId { get; set; }

    public bool EmailEnabled { get; set; }

    public bool SmsEnabled { get; set; }

    public bool PushEnabled { get; set; }

    public bool AppointmentReminders { get; set; }

    public bool VisitReminders { get; set; }

    public bool PaymentReminders { get; set; }

    public bool MarketingMessages { get; set; }

    [StringLength(10)]
    public string PreferredLanguage { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? CreatedBy { get; set; }

    public int? UpdatedBy { get; set; }

    [ForeignKey("PatientId")]
    [InverseProperty("PatientNotificationPreference")]
    public virtual Patient Patient { get; set; } = null!;
}
