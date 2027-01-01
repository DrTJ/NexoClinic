using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

/// <summary>
/// Centralized audit log table for tracking all entity changes. Populated by EF Core SaveChanges interceptor.
/// </summary>
[Table("AuditLogs", Schema = "dbo")]
[Index("Action", "Timestamp", Name = "IX_AuditLogs_Action_Timestamp", IsDescending = new[] { false, true })]
[Index("EntityType", "EntityId", "Timestamp", Name = "IX_AuditLogs_EntityType_EntityId_Timestamp", IsDescending = new[] { false, false, true })]
[Index("TableName", "Timestamp", Name = "IX_AuditLogs_TableName_Timestamp", IsDescending = new[] { false, true })]
[Index("Timestamp", Name = "IX_AuditLogs_Timestamp", AllDescending = true)]
[Index("UserId", "Timestamp", Name = "IX_AuditLogs_UserId_Timestamp", IsDescending = new[] { false, true })]
public partial class AuditLog
{
    [Key]
    public long Id { get; set; }

    /// <summary>
    /// The type of entity being audited (e.g., Patient, Appointment, Bill)
    /// </summary>
    [StringLength(100)]
    public string EntityType { get; set; } = null!;

    /// <summary>
    /// The primary key value of the entity being audited
    /// </summary>
    [StringLength(100)]
    public string EntityId { get; set; } = null!;

    /// <summary>
    /// The type of action performed (Create, Update, Delete)
    /// </summary>
    [StringLength(50)]
    public string Action { get; set; } = null!;

    /// <summary>
    /// JSON representation of the entity values before the change (NULL for Create actions)
    /// </summary>
    public string? OldValues { get; set; }

    /// <summary>
    /// JSON representation of the entity values after the change (NULL for Delete actions)
    /// </summary>
    public string? NewValues { get; set; }

    public int? UserId { get; set; }

    [StringLength(256)]
    public string? UserName { get; set; }

    public DateTime Timestamp { get; set; }

    [StringLength(100)]
    public string? TableName { get; set; }

    [StringLength(45)]
    public string? IPAddress { get; set; }

    [StringLength(100)]
    public string? SessionId { get; set; }
}
