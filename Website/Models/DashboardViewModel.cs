using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.Models;

public class DashboardViewModel
{
    public List<TodayAppointmentViewModel> TodayAppointments { get; set; } = new();
    public int TotalAppointmentsToday { get; set; }
    public int CompletedAppointmentsToday { get; set; }
    public int PendingAppointmentsToday { get; set; }
    public int CancelledAppointmentsToday { get; set; }

    // Scheduling section
    public List<DateTime> MonthDays { get; set; } = new();       // Persian month days (as Gregorian DateTimes)
    public DateTime SelectedDate { get; set; } = DateTime.Today; // Default to today
    public List<int> AvailableHours { get; set; } = new();       // Hours (e.g., 8,9,...)

    // New dashboard metrics
    public FinancialMetricsData FinancialMetrics { get; set; } = new();
    public DashboardAppointmentAnalyticsData AppointmentAnalytics { get; set; } = new();
    public PatientStatisticsData PatientStatistics { get; set; } = new();
    public List<EmployeePerformanceData> TopPerformers { get; set; } = new();
    public List<Appointment> UpcomingAppointments { get; set; } = new();
    public List<Bill> PendingPayments { get; set; } = new();

    // Widgets data for charts
    public List<ChartDataPoint> RevenueTrendData { get; set; } = new();
    public List<ChartDataPoint> AppointmentStatusData { get; set; } = new();
    public List<ChartDataPoint> EmployeePerformanceChart { get; set; } = new();
}

public class ChartDataPoint
{
    public string Label { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public string Color { get; set; } = string.Empty;
}

public class TodayAppointmentViewModel
{
    public long Id { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string PatientPhone { get; set; } = string.Empty;
    public string DoctorName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
}
