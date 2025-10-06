using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Models;

public class DashboardViewModel
{
    public List<TodayAppointmentViewModel> TodayAppointments { get; set; } = new();
    public int TotalAppointmentsToday { get; set; }
    public int CompletedAppointmentsToday { get; set; }
    public int PendingAppointmentsToday { get; set; }
    public int CancelledAppointmentsToday { get; set; }
}

public class TodayAppointmentViewModel
{
    public int Id { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string PatientPhone { get; set; } = string.Empty;
    public string DoctorName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public DateOnly AppointmentDate { get; set; }
    public TimeOnly AppointmentTime { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
}
