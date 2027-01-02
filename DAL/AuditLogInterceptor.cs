using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using RoyaClinic.DAL.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace RoyaClinic.DAL
{
    /// <summary>
    /// EF Core SaveChanges interceptor that automatically logs entity changes to the audit log
    /// </summary>
    public class AuditLogInterceptor : SaveChangesInterceptor
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        // Thread-safe storage for audit entries during a save operation
        private static readonly AsyncLocal<List<AuditLog>> _auditEntries = new();

        public AuditLogInterceptor(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        /// <summary>
        /// Called before SaveChanges or SaveChangesAsync
        /// </summary>
        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            PrepareAuditEntries(eventData.Context);
            return base.SavingChanges(eventData, result);
        }

        /// <summary>
        /// Called before SaveChangesAsync
        /// </summary>
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            PrepareAuditEntries(eventData.Context);
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        /// <summary>
        /// Called after SaveChanges or SaveChangesAsync
        /// </summary>
        public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
        {
            SaveAuditEntries(eventData.Context);
            return base.SavedChanges(eventData, result);
        }

        /// <summary>
        /// Called after SaveChangesAsync
        /// </summary>
        public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
        {
            SaveAuditEntries(eventData.Context);
            return base.SavedChangesAsync(eventData, result, cancellationToken);
        }

        /// <summary>
        /// Prepares audit entries for entities that are being added, modified, or deleted
        /// </summary>
        private void PrepareAuditEntries(DbContext context)
        {
            if (context is not ClinicDataContext) {
                return;
            }

            var auditEntries = new List<AuditLog>();
            _auditEntries.Value = auditEntries;

            // Get current user information
            var userId = GetCurrentUserId();
            var userName = GetCurrentUserName();
            var ipAddress = GetClientIpAddress();
            var sessionId = GetSessionId();

            // Get all changed entities
            foreach (var entry in context.ChangeTracker.Entries())
            {
                if (ShouldAuditEntity(entry))
                {
                    var auditEntry = CreateAuditEntry(entry, userId, userName, ipAddress, sessionId);
                    if (auditEntry != null)
                    {
                        auditEntries.Add(auditEntry);
                    }
                }
            }
        }

        /// <summary>
        /// Saves the prepared audit entries to the database
        /// </summary>
        private void SaveAuditEntries(DbContext context)
        {
            if (context is not ClinicDataContext clinicContext || _auditEntries.Value == null) {
                return;
            }

            var auditEntries = _auditEntries.Value;
            if (auditEntries.Count != 0)
            {
                clinicContext.AuditLogs.AddRange(auditEntries);
                // Note: We don't call SaveChanges here to avoid infinite recursion
                // The audit entries will be saved as part of the current transaction
            }

            _auditEntries.Value = null;
        }

        /// <summary>
        /// Determines if an entity should be audited
        /// </summary>
        private bool ShouldAuditEntity(Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry entry)
        {
            // Skip audit log entities to prevent infinite recursion
            if (entry.Entity.GetType() == typeof(AuditLog))
                return false;

            // Only audit entities with changes
            return entry.State == EntityState.Added ||
                   entry.State == EntityState.Modified ||
                   entry.State == EntityState.Deleted;
        }

        /// <summary>
        /// Creates an audit entry for the given entity entry
        /// </summary>
        private AuditLog? CreateAuditEntry(Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry entry, int? userId, string? userName, string? ipAddress, string? sessionId)
        {
            var entityType = entry.Entity.GetType().Name;
            var entityId = GetEntityId(entry.Entity);
            var tableName = GetTableName(entry.Entity.GetType());

            string? oldValues = null;
            string? newValues = null;
            string action;

            switch (entry.State)
            {
                case EntityState.Added:
                    action = "Create";
                    newValues = SerializeEntity(entry.Entity);
                    break;

                case EntityState.Deleted:
                    action = "Delete";
                    oldValues = SerializeEntity(entry.Entity);
                    break;

                case EntityState.Modified:
                    action = "Update";
                    oldValues = SerializeEntity(entry.OriginalValues.ToObject());
                    newValues = SerializeEntity(entry.CurrentValues.ToObject());
                    break;

                default:
                    return null;
            }

            return new AuditLog
            {
                // A shared patient is logged in the clinic whose record changed.
                ClinicId = (entry.Entity as IClinicOwned)?.ClinicId,
                EntityType = entityType,
                EntityId = entityId,
                Action = action,
                OldValues = oldValues,
                NewValues = newValues,
                UserId = userId,
                UserName = userName,
                TableName = tableName,
                IPAddress = ipAddress,
                SessionId = sessionId,
                Timestamp = DateTime.UtcNow
            };
        }

        /// <summary>
        /// Gets the primary key value of an entity
        /// </summary>
        private string GetEntityId(object entity)
        {
            var entityType = entity.GetType();

            // Try common key property names
            var keyProperties = new[] { "Id", "PatientId", "AppointmentId", "EmployeeId", "BillId", "VisitId" };

            foreach (var propertyName in keyProperties)
            {
                var property = entityType.GetProperty(propertyName);
                if (property != null)
                {
                    var value = property.GetValue(entity);
                    if (value != null)
                    {
                        return value.ToString() ?? "unknown";
                    }
                }
            }

            // Fallback: try to find any property ending with "Id"
            var idProperty = entityType.GetProperties()
                .FirstOrDefault(p => p.Name.EndsWith("Id") && p.PropertyType.IsValueType);

            if (idProperty != null)
            {
                var value = idProperty.GetValue(entity);
                return value?.ToString() ?? "unknown";
            }

            return "unknown";
        }

        /// <summary>
        /// Serializes an entity to JSON
        /// </summary>
        private string? SerializeEntity(object? entity)
        {
            if (entity == null) return null;

            try
            {
                var options = new JsonSerializerOptions
                {
                    WriteIndented = false, // Compact for audit log
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
                };

                return JsonSerializer.Serialize(entity, options);
            }
            catch
            {
                return $"[Serialization failed for {entity.GetType().Name}]";
            }
        }

        /// <summary>
        /// Gets the table name for an entity type
        /// </summary>
        private string? GetTableName(Type entityType)
        {
            // Try to get table name from TableAttribute
            var tableAttribute = entityType.GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.Schema.TableAttribute), false)
                .FirstOrDefault() as System.ComponentModel.DataAnnotations.Schema.TableAttribute;

            return tableAttribute?.Name ?? entityType.Name;
        }

        /// <summary>
        /// Gets the current user ID from HttpContext
        /// </summary>
        private int? GetCurrentUserId()
        {
            var userIdString = _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdString) || !int.TryParse(userIdString, out var userId))
                return null;
            return userId;
        }

        /// <summary>
        /// Gets the current user name from HttpContext
        /// </summary>
        private string? GetCurrentUserName()
        {
            return _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.Name)?.Value ??
                   _httpContextAccessor.HttpContext?.User?.FindFirst("preferred_username")?.Value;
        }

        /// <summary>
        /// Gets the client IP address from HttpContext
        /// </summary>
        private string? GetClientIpAddress()
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null) return null;

            // Try to get IP from various headers (considering proxy scenarios)
            return httpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault()
                   ?? httpContext.Request.Headers["X-Real-IP"].FirstOrDefault()
                   ?? httpContext.Connection.RemoteIpAddress?.ToString();
        }

        /// <summary>
        /// Gets the session ID from HttpContext
        /// </summary>
        private string? GetSessionId()
        {
            return _httpContextAccessor.HttpContext?.Session?.Id;
        }
    }
}
