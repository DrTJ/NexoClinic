using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("NotificationTemplates", Schema = "dbo")]
[Index("NotificationType", "IsActive", Name = "IX_NotificationTemplates_NotificationType_IsActive")]
public partial class NotificationTemplate
{
    [Key]
    public int TemplateId { get; set; }

    [StringLength(100)]
    public string TemplateName { get; set; } = null!;

    [StringLength(200)]
    public string Subject { get; set; } = null!;

    public string Body { get; set; } = null!;

    [StringLength(50)]
    public string NotificationType { get; set; } = null!;

    [StringLength(10)]
    public string Language { get; set; } = null!;

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? CreatedBy { get; set; }

    public int? UpdatedBy { get; set; }

    [InverseProperty("Template")]
    public virtual ICollection<NotificationLog> NotificationLogs { get; set; } = new List<NotificationLog>();
}
