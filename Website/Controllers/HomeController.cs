using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using RoyaClinic.Website.Models;
using RoyaClinic.DAL.Models;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Authorization;

namespace RoyaClinic.Website.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    private readonly ClinicDataContext _context;
    private readonly DashboardService _dashboardService;
    private readonly SubscriptionService _subscriptions;

    public HomeController(ILogger<HomeController> logger, ClinicDataContext context, DashboardService dashboardService, SubscriptionService subscriptions)
    {
        _logger = logger;
        _context = context;
        _dashboardService = dashboardService;
        _subscriptions = subscriptions;
    }

    /// <summary>The first page for visitors. People who are signed in go on to their own pages.</summary>
    [RoyaClinic.Website.Filters.AllowWithoutSubscription]
    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        if (User.IsInRole(AuthorizationConstants.PatientRole) && !User.HasClaim(c => c.Type == ClinicScope.ClaimType))
        {
            return RedirectToAction("Index", "MyHealth");
        }
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction(nameof(Dashboard));
        }
        return View(await _subscriptions.PlansForSale());
    }

    [RoyaClinic.Website.Filters.AllowWithoutSubscription]
    [AllowAnonymous]
    public IActionResult Privacy()
    {
        return View();
    }

    [Authorize(Policy = AuthorizationConstants.ClinicStaffPolicy)]
    public async Task<IActionResult> Dashboard(string? date)
    {
        // Parse selected date (supports Persian)
        DateTime selectedDate;
        if (!string.IsNullOrWhiteSpace(date) &&
            (Website.Helpers.PersianDateHelper.ContainsPersianNumerals(date) || Website.Helpers.PersianDateHelper.IsPersianDate(date)))
        {
            var converted = Website.Helpers.PersianDateHelper.PersianToGregorian(date, TimeSpan.Zero);
            selectedDate = (converted ?? DateTime.Today).Date;
        }
        else if (!string.IsNullOrWhiteSpace(date) && DateTime.TryParse(date, out var parsed))
        {
            selectedDate = parsed.Date;
        }
        else
        {
            selectedDate = DateTime.Today;
        }

        // Get today's appointments
        var nextDate = selectedDate.AddDays(1);
        var todayAppointments = await _context.Appointments
            .Where(a => a.StartTime >= selectedDate && a.StartTime < nextDate)
            .Include(a => a.AppointmentStatus)
            .Include(a => a.Patient)
            .Include(a => a.Employee)
            .Include(a => a.Service)
            .OrderBy(a => a.StartTime)
            .ToListAsync();

        // Compute Available Hours from AvailabilityPatterns
        // Map .NET DayOfWeek (Sunday=0..Saturday=6) to 1..7 (Monday=1..Sunday=7)
        int mappedDayOfWeek = ((int)selectedDate.DayOfWeek + 6) % 7 + 1;
        var selectedDateOnly = DateOnly.FromDateTime(selectedDate);

        var patterns = await _context.AvailabilityPatterns
            .Where(p => p.IsActive
                        && p.DayOfWeek == mappedDayOfWeek
                        && p.StartDate <= selectedDateOnly
                        && (p.EndDate == null || p.EndDate >= selectedDateOnly))
            .ToListAsync();

        var availableHours = new List<int>();
        if (patterns.Any())
        {
            var minStart = patterns.Min(p => p.StartTime);
            var maxEnd = patterns.Max(p => p.EndTime);
            var startHour = minStart.Hour;
            var endHour = maxEnd.Hour; // exclusive
            for (int h = startHour; h < endHour; h++)
            {
                availableHours.Add(h);
            }
        }

        // Ensure rows exist for any hours that already have appointments,
        // so their badges can render on page load even if patterns don't cover them
        if (todayAppointments.Any())
        {
            foreach (var hour in todayAppointments.Select(a => a.StartTime.Hour).Distinct())
            {
                if (!availableHours.Contains(hour))
                {
                    availableHours.Add(hour);
                }
            }
            availableHours = availableHours.Distinct().OrderBy(h => h).ToList();
        }

        // Build Persian month days for ribbon
        var pc = new System.Globalization.PersianCalendar();
        var pYear = pc.GetYear(selectedDate);
        var pMonth = pc.GetMonth(selectedDate);
        var daysInMonth = pc.GetDaysInMonth(pYear, pMonth);
        var monthDays = new List<DateTime>(daysInMonth);
        for (int d = 1; d <= daysInMonth; d++)
        {
            var g = Website.Helpers.PersianDateHelper.PersianToGregorian($"{pYear:D4}/{pMonth:D2}/{d:D2}", TimeSpan.Zero);
            if (g.HasValue) monthDays.Add(g.Value.Date);
        }

        // Get dashboard metrics from service
        var financialMetrics = await _dashboardService.GetFinancialMetrics();
        var appointmentAnalytics = await _dashboardService.GetAppointmentAnalytics();
        var patientStatistics = await _dashboardService.GetPatientStatistics();
        var upcomingAppointments = await _dashboardService.GetUpcomingAppointments(7);
        var pendingPayments = await _dashboardService.GetPendingPayments();
        var employeePerformance = await _dashboardService.GetEmployeePerformanceData();

        // Prepare chart data
        var revenueTrendData = financialMetrics.RevenueTrend
            .Select((value, index) => new ChartDataPoint
            {
                Label = DateTime.Today.AddMonths(-5 + index).ToString("MMM yyyy"),
                Value = value,
                Color = "#4CAF50"
            }).ToList();

        var appointmentStatusData = new List<ChartDataPoint>
        {
            new ChartDataPoint { Label = "Completed", Value = appointmentAnalytics.TodayCompletedAppointments, Color = "#4CAF50" },
            new ChartDataPoint { Label = "Pending", Value = appointmentAnalytics.TodayTotalAppointments - appointmentAnalytics.TodayCompletedAppointments - appointmentAnalytics.TodayNoShowAppointments - appointmentAnalytics.TodayCancelledAppointments, Color = "#FF9800" },
            new ChartDataPoint { Label = "No Show", Value = appointmentAnalytics.TodayNoShowAppointments, Color = "#F44336" },
            new ChartDataPoint { Label = "Cancelled", Value = appointmentAnalytics.TodayCancelledAppointments, Color = "#9E9E9E" }
        };

        var employeePerformanceChart = employeePerformance
            .OrderByDescending(e => e.RevenueGenerated)
            .Take(5)
            .Select(e => new ChartDataPoint
            {
                Label = e.EmployeeName,
                Value = e.RevenueGenerated,
                Color = "#2196F3"
            }).ToList();

        var dashboardData = new DashboardViewModel
        {
            TodayAppointments = todayAppointments.Select(a => new TodayAppointmentViewModel
            {
                Id = a.AppointmentId,
                PatientName = $"{a.Patient.FirstName} {a.Patient.LastName}",
                PatientPhone = a.Patient.Phone,
                DoctorName = $"{a.Employee.FirstName} {a.Employee.LastName}",
                ServiceName = a.Service.Name,
                StartTime = a.StartTime,
                Status = a.AppointmentStatus.AppointmentStatusTitle_En,
                Notes = a.ClinicalNotes
            }).ToList(),
            TotalAppointmentsToday = todayAppointments.Count,
            CompletedAppointmentsToday = todayAppointments.Count(a => a.AppointmentStatusId == AppointmentStatus.Completed_2),
            PendingAppointmentsToday = todayAppointments.Count(a => a.AppointmentStatusId == AppointmentStatus.Scheduled_3),
            CancelledAppointmentsToday = todayAppointments.Count(a => a.AppointmentStatusId == AppointmentStatus.Cancelled_4),
            SelectedDate = selectedDate,
            AvailableHours = availableHours,
            MonthDays = monthDays,

            // New dashboard metrics
            FinancialMetrics = financialMetrics,
            AppointmentAnalytics = appointmentAnalytics,
            PatientStatistics = patientStatistics,
            TopPerformers = employeePerformance.OrderByDescending(e => e.RevenueGenerated).Take(5).ToList(),
            UpcomingAppointments = upcomingAppointments,
            PendingPayments = pendingPayments.Take(10).ToList(), // Show top 10 pending payments

            // Chart data
            RevenueTrendData = revenueTrendData,
            AppointmentStatusData = appointmentStatusData,
            EmployeePerformanceChart = employeePerformanceChart
        };

        // Pre-populate hourly selections for the selected date
        var hourlySelections = todayAppointments
            .GroupBy(a => a.StartTime.Hour)
            .ToDictionary(
                g => g.Key,
                g => g.Select(a => new
                {
                    patientId = a.PatientId,
                    fullName = a.Patient.FirstName + " " + a.Patient.LastName,
                    roomId = a.RoomId
                }).ToList()
            );

        ViewBag.HourlySelectionsJson = System.Text.Json.JsonSerializer.Serialize(hourlySelections);

        // Rooms for room suggestions in schedule input
        var roomsList = await _context.Rooms
            .OrderBy(r => r.RoomId)
            .Select(r => new
            {
                roomId = r.RoomId,
                code = r.RoomCode,
                title = r.RoomTitle
            })
            .ToListAsync();
        ViewBag.RoomsJson = System.Text.Json.JsonSerializer.Serialize(roomsList);

        return View(dashboardData);
    }

    [Authorize(Policy = AuthorizationConstants.AdminOnlyPolicy)]
    public IActionResult ApiDocumentation()
    {
        return View();
    }

    [RoyaClinic.Website.Filters.AllowWithoutSubscription]
    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        var exception = HttpContext.Items["Exception"] as Exception;
        var requestId = HttpContext.Items["RequestId"] as string ?? Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        var isDevelopment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();

        var errorViewModel = new ErrorViewModel
        {
            RequestId = requestId,
            Exception = exception,
            ShowExceptionDetails = isDevelopment
        };

        if (exception != null)
        {
            _logger.LogError(exception, 
                "Error page displayed. RequestId: {RequestId}, Path: {Path}",
                requestId,
                HttpContext.Request.Path);
        }

        return View(errorViewModel);
    }
}

public class AppointmentStatus
{
    public const int Pending_0 = 0;
    public const int InProgress_1 = 1;
    public const int Completed_2 = 2;
    public const int Scheduled_3 = 3;
    public const int Cancelled_4 = 4;
    public const int NoShow_5 = 5;
    public const int Confirmed_6 = 6;
}
