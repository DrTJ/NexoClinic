using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.ClinicStaffPolicy)]
    public class ReportController : Controller
    {
        private readonly ReportService _reports;

        public ReportController(ReportService reports) => _reports = reports;

        // GET: Report
        public IActionResult Index() => View();

        // GET: Report/Financial
        public Task<IActionResult> Financial(ReportFilter filter, string? format) => Show(nameof(Financial), filter, format);

        // GET: Report/AppointmentAnalytics
        public Task<IActionResult> AppointmentAnalytics(ReportFilter filter, string? format) => Show(nameof(AppointmentAnalytics), filter, format);

        // GET: Report/EmployeeProductivity
        public Task<IActionResult> EmployeeProductivity(ReportFilter filter, string? format) => Show(nameof(EmployeeProductivity), filter, format);

        // GET: Report/ServicePerformance
        public Task<IActionResult> ServicePerformance(ReportFilter filter, string? format) => Show(nameof(ServicePerformance), filter, format);

        // GET: Report/PatientStatistics
        public Task<IActionResult> PatientStatistics(ReportFilter filter, string? format) => Show(nameof(PatientStatistics), filter, format);

        private async Task<IActionResult> Show(string name, ReportFilter filter, string? format)
        {
            var report = await _reports.Create(name, filter);
            return format == "excel"
                ? File(_reports.ToExcel(report!), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{name}-{DateTime.Now:yyyyMMdd}.xlsx")
                : View("Table", report);
        }
    }
}
