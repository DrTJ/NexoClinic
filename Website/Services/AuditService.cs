using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using System.IO;
using System.Text;

namespace RoyaClinic.Website.Services
{
    public class AuditService
    {
        private readonly ClinicDataContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AuditService(ClinicDataContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        /// <summary>
        /// Logs an entity change to the audit log
        /// </summary>
        /// <param name="entityType">The type of entity being audited</param>
        /// <param name="entityId">The primary key of the entity</param>
        /// <param name="action">The action performed (Create, Update, Delete)</param>
        /// <param name="oldValues">The entity values before the change (JSON)</param>
        /// <param name="newValues">The entity values after the change (JSON)</param>
        /// <param name="tableName">The database table name</param>
        public async Task LogEntityChange(string entityType, string entityId, string action, string? oldValues = null, string? newValues = null, string? tableName = null)
        {
            var auditLog = new AuditLog
            {
                EntityType = entityType,
                EntityId = entityId,
                Action = action,
                OldValues = oldValues,
                NewValues = newValues,
                TableName = tableName,
                Timestamp = DateTime.UtcNow
            };

            // Get current user information
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext?.User?.Identity?.IsAuthenticated == true)
            {
                var userIdString = httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!string.IsNullOrEmpty(userIdString) && int.TryParse(userIdString, out var userId))
                {
                    auditLog.UserId = userId;
                }
                auditLog.UserName = httpContext.User.FindFirst(ClaimTypes.Name)?.Value ??
                                   httpContext.User.FindFirst("preferred_username")?.Value;

                // Get IP address
                auditLog.IPAddress = GetClientIpAddress(httpContext);

                // Get session ID
                auditLog.SessionId = httpContext.Session?.Id;
            }

            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();
        }

        /// <summary>
        /// Logs a create operation
        /// </summary>
        /// <param name="entity">The entity that was created</param>
        public async Task LogCreate<T>(T entity) where T : class
        {
            var entityType = typeof(T).Name;
            var entityId = GetEntityId(entity);
            var newValues = SerializeEntity(entity);
            var tableName = GetTableName<T>();

            await LogEntityChange(entityType, entityId, "Create", null, newValues, tableName);
        }

        /// <summary>
        /// Logs an update operation
        /// </summary>
        /// <param name="oldEntity">The entity before the update</param>
        /// <param name="newEntity">The entity after the update</param>
        public async Task LogUpdate<T>(T oldEntity, T newEntity) where T : class
        {
            var entityType = typeof(T).Name;
            var entityId = GetEntityId(newEntity);
            var oldValues = SerializeEntity(oldEntity);
            var newValues = SerializeEntity(newEntity);
            var tableName = GetTableName<T>();

            await LogEntityChange(entityType, entityId, "Update", oldValues, newValues, tableName);
        }

        /// <summary>
        /// Logs a delete operation
        /// </summary>
        /// <param name="entity">The entity that was deleted</param>
        public async Task LogDelete<T>(T entity) where T : class
        {
            var entityType = typeof(T).Name;
            var entityId = GetEntityId(entity);
            var oldValues = SerializeEntity(entity);
            var tableName = GetTableName<T>();

            await LogEntityChange(entityType, entityId, "Delete", oldValues, null, tableName);
        }

        /// <summary>
        /// Queries audit logs with filters
        /// </summary>
        /// <param name="entityType">Filter by entity type</param>
        /// <param name="entityId">Filter by entity ID</param>
        /// <param name="userId">Filter by user ID</param>
        /// <param name="action">Filter by action</param>
        /// <param name="startDate">Filter by start date</param>
        /// <param name="endDate">Filter by end date</param>
        /// <param name="page">Page number (1-based)</param>
        /// <param name="pageSize">Number of records per page</param>
        /// <returns>Paged list of audit logs</returns>
        public async Task<(List<AuditLog> Items, int TotalCount)> QueryAuditLogs(
            string? entityType = null,
            string? entityId = null,
            int? userId = null,
            string? action = null,
            DateTime? startDate = null,
            DateTime? endDate = null,
            int page = 1,
            int pageSize = 50)
        {
            var query = _context.AuditLogs.AsQueryable();

            if (!string.IsNullOrEmpty(entityType))
                query = query.Where(a => a.EntityType == entityType);

            if (!string.IsNullOrEmpty(entityId))
                query = query.Where(a => a.EntityId == entityId);

            if (userId.HasValue)
                query = query.Where(a => a.UserId == userId.Value);

            if (!string.IsNullOrEmpty(action))
                query = query.Where(a => a.Action == action);

            if (startDate.HasValue)
                query = query.Where(a => a.Timestamp >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(a => a.Timestamp <= endDate.Value);

            var totalCount = await query.CountAsync();

            var items = await query
                .OrderByDescending(a => a.Timestamp)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, totalCount);
        }

        /// <summary>
        /// Gets audit logs for a specific entity
        /// </summary>
        /// <param name="entityType">The entity type</param>
        /// <param name="entityId">The entity ID</param>
        /// <returns>List of audit logs for the entity</returns>
        public async Task<List<AuditLog>> GetEntityAuditTrail(string entityType, string entityId)
        {
            return await _context.AuditLogs
                .Where(a => a.EntityType == entityType && a.EntityId == entityId)
                .OrderByDescending(a => a.Timestamp)
                .ToListAsync();
        }

        /// <summary>
        /// Exports audit logs to CSV format
        /// </summary>
        /// <param name="auditLogs">The audit logs to export</param>
        /// <returns>CSV content as string</returns>
        public string ExportToCsv(List<AuditLog> auditLogs)
        {
            var csv = new StringBuilder();

            // Add header
            csv.AppendLine("Id,EntityType,EntityId,Action,UserName,Timestamp,TableName,IPAddress");

            // Add data rows
            foreach (var log in auditLogs)
            {
                csv.AppendLine($"{log.Id},\"{EscapeCsv(log.EntityType)}\",\"{EscapeCsv(log.EntityId)}\",\"{EscapeCsv(log.Action)}\",\"{EscapeCsv(log.UserName)}\",\"{log.Timestamp:yyyy-MM-dd HH:mm:ss}\",\"{EscapeCsv(log.TableName)}\",\"{EscapeCsv(log.IPAddress)}\"");
            }

            return csv.ToString();
        }

        /// <summary>
        /// Exports audit logs to Excel format (CSV with Excel headers)
        /// </summary>
        /// <param name="auditLogs">The audit logs to export</param>
        /// <returns>Excel-compatible CSV content</returns>
        public string ExportToExcel(List<AuditLog> auditLogs)
        {
            // For Excel, we can use the same CSV format but with different headers
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext != null)
            {
                httpContext.Response.Headers.Add("Content-Disposition", "attachment; filename=audit_logs.csv");
                httpContext.Response.Headers.Add("Content-Type", "application/vnd.ms-excel");
            }

            return ExportToCsv(auditLogs);
        }

        /// <summary>
        /// Gets audit statistics
        /// </summary>
        /// <param name="days">Number of days to look back</param>
        /// <returns>Audit statistics</returns>
        public async Task<AuditStatistics> GetAuditStatistics(int days = 30)
        {
            var startDate = DateTime.UtcNow.AddDays(-days);

            var stats = await _context.AuditLogs
                .Where(a => a.Timestamp >= startDate)
                .GroupBy(a => 1)
                .Select(g => new
                {
                    TotalLogs = g.Count(),
                    CreateCount = g.Count(a => a.Action == "Create"),
                    UpdateCount = g.Count(a => a.Action == "Update"),
                    DeleteCount = g.Count(a => a.Action == "Delete"),
                    UniqueUsers = g.Select(a => a.UserId).Distinct().Count(),
                    MostActiveEntityType = g.GroupBy(a => a.EntityType)
                        .OrderByDescending(eg => eg.Count())
                        .Select(eg => eg.Key)
                        .FirstOrDefault()
                })
                .FirstOrDefaultAsync();

            return new AuditStatistics
            {
                TotalLogs = stats?.TotalLogs ?? 0,
                CreateCount = stats?.CreateCount ?? 0,
                UpdateCount = stats?.UpdateCount ?? 0,
                DeleteCount = stats?.DeleteCount ?? 0,
                UniqueUsers = stats?.UniqueUsers ?? 0,
                MostActiveEntityType = stats?.MostActiveEntityType,
                PeriodDays = days
            };
        }

        // Private helper methods

        private string GetEntityId<T>(T entity) where T : class
        {
            // Try to get the Id property value
            var idProperty = typeof(T).GetProperty("Id");
            if (idProperty != null)
            {
                var value = idProperty.GetValue(entity);
                return value?.ToString() ?? "unknown";
            }

            // Fallback for entities with different key names
            var keyProperties = typeof(T).GetProperties()
                .Where(p => p.Name.EndsWith("Id") || p.Name.Equals("Id", StringComparison.OrdinalIgnoreCase))
                .FirstOrDefault();

            if (keyProperties != null)
            {
                var value = keyProperties.GetValue(entity);
                return value?.ToString() ?? "unknown";
            }

            return "unknown";
        }

        private string? SerializeEntity<T>(T entity) where T : class
        {
            if (entity == null) return null;

            try
            {
                // Serialize with indentation for readability
                var options = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                };

                return JsonSerializer.Serialize(entity, options);
            }
            catch
            {
                return $"[Serialization failed for {typeof(T).Name}]";
            }
        }

        private string? GetTableName<T>() where T : class
        {
            // Try to get table name from TableAttribute
            var tableAttribute = typeof(T).GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.Schema.TableAttribute), false)
                .FirstOrDefault() as System.ComponentModel.DataAnnotations.Schema.TableAttribute;

            return tableAttribute?.Name;
        }

        private string GetClientIpAddress(HttpContext httpContext)
        {
            // Try to get IP from various headers (considering proxy scenarios)
            var ip = httpContext.Request.Headers["X-Forwarded-For"].FirstOrDefault()
                   ?? httpContext.Request.Headers["X-Real-IP"].FirstOrDefault()
                   ?? httpContext.Connection.RemoteIpAddress?.ToString();

            return ip ?? "unknown";
        }

        private string EscapeCsv(string? value)
        {
            if (string.IsNullOrEmpty(value)) return "";

            // Escape quotes by doubling them and wrap in quotes if contains comma, quote, or newline
            if (value.Contains("\"") || value.Contains(",") || value.Contains("\n") || value.Contains("\r"))
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }

            return value;
        }
    }

    // Data classes for audit statistics
    public class AuditStatistics
    {
        public int TotalLogs { get; set; }
        public int CreateCount { get; set; }
        public int UpdateCount { get; set; }
        public int DeleteCount { get; set; }
        public int UniqueUsers { get; set; }
        public string? MostActiveEntityType { get; set; }
        public int PeriodDays { get; set; }
    }
}
