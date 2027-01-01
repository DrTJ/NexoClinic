using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Models;
using System.Text;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.AdminOnlyPolicy)]
    public class AuditLogController : Controller
    {
        private readonly AuditService _auditService;

        public AuditLogController(AuditService auditService)
        {
            _auditService = auditService;
        }

        // GET: AuditLog
        public async Task<IActionResult> Index(
            string? entityType,
            string? entityId,
            int? userId,
            string? action,
            DateTime? startDate,
            DateTime? endDate,
            int page = 1,
            int pageSize = 50)
        {
            // Set default date range if not provided (last 30 days)
            if (!startDate.HasValue)
            {
                startDate = DateTime.Today.AddDays(-30);
            }
            if (!endDate.HasValue)
            {
                endDate = DateTime.Today.AddDays(1).AddTicks(-1); // End of today
            }

            var (auditLogs, totalCount) = await _auditService.QueryAuditLogs(
                entityType: entityType,
                entityId: entityId,
                userId: userId,
                action: action,
                startDate: startDate,
                endDate: endDate,
                page: page,
                pageSize: pageSize);

            // Get audit statistics for the same period
            var statistics = await _auditService.GetAuditStatistics(30);

            var viewModel = new AuditLogIndexViewModel
            {
                AuditLogs = auditLogs,
                CurrentPage = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize),
                EntityType = entityType,
                EntityId = entityId,
                UserId = userId,
                Action = action,
                StartDate = startDate.Value,
                EndDate = endDate.Value,
                Statistics = statistics
            };

            return View(viewModel);
        }

        // GET: AuditLog/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            // Get the specific audit log entry
            var (auditLogs, _) = await _auditService.QueryAuditLogs(page: 1, pageSize: 1);
            var auditLog = auditLogs.FirstOrDefault(a => a.Id == id);

            if (auditLog == null)
            {
                return NotFound();
            }

            // Get related audit entries for the same entity
            var relatedLogs = await _auditService.GetEntityAuditTrail(auditLog.EntityType, auditLog.EntityId);

            var viewModel = new AuditLogDetailsViewModel
            {
                AuditLog = auditLog,
                RelatedAuditLogs = relatedLogs.Where(a => a.Id != auditLog.Id).OrderByDescending(a => a.Timestamp).ToList()
            };

            return View(viewModel);
        }

        // GET: AuditLog/EntityTrail?entityType=Patient&entityId=123
        public async Task<IActionResult> EntityTrail(string entityType, string entityId)
        {
            if (string.IsNullOrEmpty(entityType) || string.IsNullOrEmpty(entityId))
            {
                return BadRequest("Entity type and entity ID are required.");
            }

            var auditTrail = await _auditService.GetEntityAuditTrail(entityType, entityId);

            var viewModel = new AuditLogEntityTrailViewModel
            {
                EntityType = entityType,
                EntityId = entityId,
                AuditLogs = auditTrail.OrderByDescending(a => a.Timestamp).ToList()
            };

            return View(viewModel);
        }

        // GET: AuditLog/Export
        public async Task<IActionResult> Export(
            string? entityType,
            string? entityId,
            int? userId,
            string? action,
            DateTime? startDate,
            DateTime? endDate,
            string format = "csv")
        {
            // Get all matching audit logs (no pagination for export)
            var (auditLogs, _) = await _auditService.QueryAuditLogs(
                entityType: entityType,
                entityId: entityId,
                userId: userId,
                action: action,
                startDate: startDate,
                endDate: endDate,
                page: 1,
                pageSize: int.MaxValue); // Get all records

            if (format.ToLower() == "excel")
            {
                var csvContent = _auditService.ExportToExcel(auditLogs);
                return File(csvContent, "application/vnd.ms-excel", fileDownloadName: $"audit_logs_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            }
            else
            {
                var csvContent = _auditService.ExportToCsv(auditLogs);
                return File(csvContent, "text/csv", fileDownloadName: $"audit_logs_{DateTime.Now:yyyyMMdd_HHmmss}.csv");
            }
        }

        // GET: AuditLog/Statistics
        public async Task<IActionResult> Statistics(int days = 30)
        {
            var statistics = await _auditService.GetAuditStatistics(days);
            return View(statistics);
        }
    }
}
