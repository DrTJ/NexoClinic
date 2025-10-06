using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using RoyaClinic.Website.Models;
using RoyaClinic.DAL.Models;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.Website.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index()
    {
        var context = new DAL.Models.ClinicDataContext();
        var list = context.Patients.ToList();
        
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    public IActionResult Dashboard()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var context = new ClinicDataContext();
        
        var todayAppointments = context.Appointments
            .Where(a => a.AppointmentDate == today)
            .Include(a => a.Patient)
            .Include(a => a.Employee)
            .Include(a => a.Service)
            .OrderBy(a => a.AppointmentTime)
            .ToList();

        var dashboardData = new DashboardViewModel
        {
            TodayAppointments = todayAppointments.Select(a => new TodayAppointmentViewModel
            {
                Id = a.Id,
                PatientName = $"{a.Patient.FirstName} {a.Patient.LastName}",
                PatientPhone = a.Patient.Phone,
                DoctorName = $"{a.Employee.FirstName} {a.Employee.LastName}",
                ServiceName = a.Service.Name,
                AppointmentDate = a.AppointmentDate,
                AppointmentTime = a.AppointmentTime,
                Status = a.Status,
                Notes = a.Notes
            }).ToList(),
            TotalAppointmentsToday = todayAppointments?.Count ?? 0,
            CompletedAppointmentsToday = todayAppointments?.Count(a => a.Status == "Completed") ?? 0,
            PendingAppointmentsToday = todayAppointments?.Count(a => a.Status == "Pending") ?? 0,
            CancelledAppointmentsToday = todayAppointments?.Count(a => a.Status == "Cancelled") ?? 0
        };

        return View(dashboardData);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
