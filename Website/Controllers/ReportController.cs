using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Authorization;
using System;
using System.Threading.Tasks;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.ClinicStaffPolicy)]
    public class ReportController : Controller
    {
        private readonly ReportService _reportService;

        public ReportController(ReportService reportService)
        {
            _reportService = reportService;
        }

        // GET: Report
        public IActionResult Index()
        {
            return View();
        }

        // GET: Report/Financial
        public async Task<IActionResult> Financial(DateTime? startDate, DateTime? endDate, string groupBy = "Monthly")
        {
            if (!startDate.HasValue) startDate = DateTime.Now.AddMonths(-3);
            if (!endDate.HasValue) endDate = DateTime.Now;

            var data = await _reportService.GetFinancialSummary(startDate.Value, endDate.Value, groupBy);

            ViewBag.StartDate = startDate.Value.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate.Value.ToString("yyyy-MM-dd");
            ViewBag.GroupBy = groupBy;

            return View(data);
        }

        // GET: Report/AppointmentAnalytics
        public async Task<IActionResult> AppointmentAnalytics(DateTime? startDate, DateTime? endDate, long? practitionerId, long? serviceId)
        {
            if (!startDate.HasValue) startDate = DateTime.Now.AddMonths(-1);
            if (!endDate.HasValue) endDate = DateTime.Now;

            var data = await _reportService.GetAppointmentAnalytics(startDate.Value, endDate.Value, practitionerId, serviceId);

            ViewBag.StartDate = startDate.Value.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate.Value.ToString("yyyy-MM-dd");
            ViewBag.PractitionerId = practitionerId;
            ViewBag.ServiceId = serviceId;

            return View(data);
        }

        // GET: Report/EmployeeProductivity
        public async Task<IActionResult> EmployeeProductivity(DateTime? startDate, DateTime? endDate, long? employeeId)
        {
            if (!startDate.HasValue) startDate = DateTime.Now.AddMonths(-1);
            if (!endDate.HasValue) endDate = DateTime.Now;

            var data = await _reportService.GetEmployeeProductivity(startDate.Value, endDate.Value, employeeId);

            ViewBag.StartDate = startDate.Value.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate.Value.ToString("yyyy-MM-dd");
            ViewBag.EmployeeId = employeeId;

            return View(data);
        }

        // GET: Report/ServicePerformance
        public async Task<IActionResult> ServicePerformance(DateTime? startDate, DateTime? endDate, long? serviceId)
        {
            if (!startDate.HasValue) startDate = DateTime.Now.AddMonths(-1);
            if (!endDate.HasValue) endDate = DateTime.Now;

            var data = await _reportService.GetServicePerformance(startDate.Value, endDate.Value, serviceId);

            ViewBag.StartDate = startDate.Value.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate.Value.ToString("yyyy-MM-dd");
            ViewBag.ServiceId = serviceId;

            return View(data);
        }

        // GET: Report/PatientStatistics
        public async Task<IActionResult> PatientStatistics(DateTime? startDate, DateTime? endDate, int minVisits = 1)
        {
            var data = await _reportService.GetPatientStatistics(startDate, endDate, minVisits);

            ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");
            ViewBag.MinVisits = minVisits;

            return View(data);
        }

        // POST: Report/ExportToExcel
        [HttpPost]
        [RoyaClinic.Website.Filters.ReadsOnly]
        public async Task<IActionResult> ExportToExcel(string reportType, DateTime startDate, DateTime endDate,
            long? practitionerId = null, long? serviceId = null, long? employeeId = null, int minVisits = 1)
        {
            // This is a placeholder for Excel export functionality
            // In a real implementation, you would use a library like EPPlus or ClosedXML

            TempData["InfoMessage"] = "Excel export functionality will be implemented in the next phase.";
            return RedirectToAction(reportType, new { startDate, endDate, practitionerId, serviceId, employeeId, minVisits });
        }

        // POST: Report/ExportToPdf
        [HttpPost]
        [RoyaClinic.Website.Filters.ReadsOnly]
        public async Task<IActionResult> ExportToPdf(string reportType, DateTime startDate, DateTime endDate,
            long? practitionerId = null, long? serviceId = null, long? employeeId = null, int minVisits = 1)
        {
            // This is a placeholder for PDF export functionality
            // In a real implementation, you would use a library like iTextSharp or PdfSharp

            TempData["InfoMessage"] = "PDF export functionality will be implemented in the next phase.";
            return RedirectToAction(reportType, new { startDate, endDate, practitionerId, serviceId, employeeId, minVisits });
        }

        // GET: Report/DashboardData (API endpoint for dashboard widgets)
        [HttpGet]
        public async Task<IActionResult> DashboardData()
        {
            var metrics = await _reportService.GetDashboardMetrics();
            return Json(metrics);
        }
    }
}
