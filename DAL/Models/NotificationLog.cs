using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("NotificationLogs", Schema = "dbo")]
[Index("AppointmentId", Name = "IX_NotificationLogs_AppointmentId")]
[Index("PatientId", Name = "IX_NotificationLogs_PatientId")]
[Index("ScheduledAt", Name = "IX_NotificationLogs_ScheduledAt")]
[Index("Status", "SentAt", Name = "IX_NotificationLogs_Status_SentAt", IsDescending = new[] { false, true })]
[Index("VisitId", Name = "IX_NotificationLogs_VisitId")]
public partial class NotificationLog
{
    [Key]
    public long LogId { get; set; }

    public long PatientId { get; set; }

    public long? AppointmentId { get; set; }

    public long? VisitId { get; set; }

    public int? TemplateId { get; set; }

    [StringLength(50)]
    public string NotificationType { get; set; } = null!;

    [StringLength(200)]
    public string? Subject { get; set; }

    public string Message { get; set; } = null!;

    [StringLength(255)]
    public string Recipient { get; set; } = null!;

    [StringLength(50)]
    public string Status { get; set; } = null!;

    [StringLength(500)]
    public string? ErrorMessage { get; set; }

    public DateTime? SentAt { get; set; }

    public DateTime? ScheduledAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public int? CreatedBy { get; set; }

    [ForeignKey("AppointmentId")]
    [InverseProperty("NotificationLogs")]
    public virtual Appointment? Appointment { get; set; }

    [ForeignKey("PatientId")]
    [InverseProperty("NotificationLogs")]
    public virtual Patient Patient { get; set; } = null!;

    [ForeignKey("TemplateId")]
    [InverseProperty("NotificationLogs")]
    public virtual NotificationTemplate? Template { get; set; }

    [ForeignKey("VisitId")]
    [InverseProperty("NotificationLogs")]
    public virtual Visit? Visit { get; set; }
}
