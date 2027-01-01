using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.Models
{
    public class AuditLogIndexViewModel
    {
        public List<AuditLog> AuditLogs { get; set; } = new();
        public int CurrentPage { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }

        // Filter properties
        public string? EntityType { get; set; }
        public string? EntityId { get; set; }
        public int? UserId { get; set; }
        public string? Action { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        // Statistics
        public AuditStatistics Statistics { get; set; } = new();

        // Helper properties
        public bool HasPreviousPage => CurrentPage > 1;
        public bool HasNextPage => CurrentPage < TotalPages;
        public int PreviousPage => CurrentPage - 1;
        public int NextPage => CurrentPage + 1;
    }

    public class AuditLogDetailsViewModel
    {
        public AuditLog AuditLog { get; set; } = null!;
        public List<AuditLog> RelatedAuditLogs { get; set; } = new();

        // Helper properties for display
        public string? OldValuesFormatted => FormatJson(AuditLog.OldValues);
        public string? NewValuesFormatted => FormatJson(AuditLog.NewValues);

        private string? FormatJson(string? json)
        {
            if (string.IsNullOrEmpty(json)) return null;

            try
            {
                // Try to format as readable JSON
                using var doc = System.Text.Json.JsonDocument.Parse(json);
                return System.Text.Json.JsonSerializer.Serialize(doc, new System.Text.Json.JsonSerializerOptions
                {
                    WriteIndented = true
                });
            }
            catch
            {
                return json; // Return as-is if not valid JSON
            }
        }
    }

    public class AuditLogEntityTrailViewModel
    {
        public string EntityType { get; set; } = string.Empty;
        public string EntityId { get; set; } = string.Empty;
        public List<AuditLog> AuditLogs { get; set; } = new();

        // Helper properties
        public string EntityDisplayName => $"{EntityType} {EntityId}";
        public int TotalChanges => AuditLogs.Count;
        public DateTime? FirstChange => AuditLogs.Min(a => (DateTime?)a.Timestamp);
        public DateTime? LastChange => AuditLogs.Max(a => (DateTime?)a.Timestamp);
    }

    public class AuditLogFilterViewModel
    {
        public string? EntityType { get; set; }
        public string? EntityId { get; set; }
        public int? UserId { get; set; }
        public string? Action { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 50;

        // Available options for dropdowns
        public List<string> AvailableEntityTypes { get; set; } = new();
        public List<string> AvailableActions { get; set; } = new();
        public List<string> AvailableUsers { get; set; } = new();
    }
}
