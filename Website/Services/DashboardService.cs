using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RoyaClinic.Website.Services
{
    public class DashboardService
    {
        private readonly ClinicDataContext _context;
        private readonly PriceService _prices;

        public DashboardService(ClinicDataContext context, PriceService prices)
        {
            _prices = prices;
            _context = context;
        }

        /// <summary>
        /// Gets upcoming appointments for the next N days
        /// </summary>
        /// <param name="daysAhead">Number of days to look ahead (default: 7)</param>
        /// <returns>List of upcoming appointments</returns>
        public async Task<List<Appointment>> GetUpcomingAppointments(int daysAhead = 7)
        {
            var startDate = DateTime.Today.Date;
            var endDate = startDate.AddDays(daysAhead);

            return await _context.Appointments
                .Include(x => x.AppointmentStatus)
                .Include(a => a.Patient)
                // .Include(a => a.Employee)
                .Include(a => a.Service)
                .Where(a => a.StartTime >= startDate
                         && a.StartTime <= endDate
                         && a.AppointmentStatus.AppointmentStatusTitle_En != "Cancelled"
                         && a.AppointmentStatus.AppointmentStatusTitle_En != "NoShow")
                .OrderBy(a => a.StartTime)
                .ToListAsync();
        }

        /// <summary>
        /// Gets pending payments (unpaid bills)
        /// </summary>
        /// <returns>List of pending bills</returns>
        public async Task<List<Bill>> GetPendingPayments()
        {
            return await _context.Bills
                .Include(b => b.Patient)
                .Include(b => b.Service)
                .Include(b => b.BillStatus)
                .Where(b => !b.IsPaid && b.BillStatus.StatusName != "Cancelled")
                .OrderByDescending(b => b.DueDate)
                .ThenByDescending(b => b.CreatedAt)
                .ToListAsync();
        }

        /// <summary>
        /// Gets employee performance metrics for the current month
        /// </summary>
        /// <returns>List of employee performance data</returns>
        public async Task<List<EmployeePerformanceData>> GetEmployeePerformanceData()
        {
            var currentMonth = DateTime.Today.Month;
            var currentYear = DateTime.Today.Year;

            var employees = _context.Employees
                .Where(e => e.IsActive)
                .ToList()
                .Select(x => new {
                    Employee = x,
                    Appointments =_context.Appointments.Include(x => x.AppointmentStatus).Include(x => x.Service)
                                                       .Where(w => w.EmployeeId == x.EmployeeId &&
                                                                   w.StartTime.Year == currentYear &&
                                                                   w.StartTime.Month == currentMonth &&
                                                                   w.AppointmentStatus.AppointmentStatusTitle_En != "Cancelled" &&
                                                                   w.AppointmentStatus.AppointmentStatusTitle_En != "NoShow")
                                                        .ToList(),
                    Visits = x.Visits
                        .Where(v => v.VisitDateTime.Year == currentYear
                                 && v.VisitDateTime.Month == currentMonth)
                        .ToList()
                })
                .ToList();

            var prices = await _prices.Load(employees.SelectMany(e => e.Appointments).Select(a => a.PatientId).ToArray());
            return employees.Select(e => new EmployeePerformanceData
            {
                EmployeeId = e.Employee.EmployeeId,
                EmployeeName = $"{e.Employee.FirstName} {e.Employee.LastName}",
                TotalAppointments = e.Appointments.Count,
                CompletedAppointments = e.Appointments.Count(a => a.AppointmentStatus.AppointmentStatusTitle_En == "Completed"),
                TotalVisits = e.Visits.Count,
                RevenueGenerated = e.Appointments
                    .Where(a => a.AppointmentStatus.AppointmentStatusTitle_En == "Completed")
                    .Sum(a => prices.Get(a.Service, a.PatientId, a.ClinicBranchId))
            }).ToList();
        }

        /// <summary>
        /// Calculates financial metrics for the dashboard
        /// </summary>
        /// <returns>Financial metrics data</returns>
        public async Task<FinancialMetricsData> GetFinancialMetrics()
        {
            var currentMonth = DateTime.Today.Month;
            var currentYear = DateTime.Today.Year;
            var lastMonth = currentMonth == 1 ? 12 : currentMonth - 1;
            var lastMonthYear = currentMonth == 1 ? currentYear - 1 : currentYear;

            // Current month revenue
            var currentMonthRevenue = await _context.Bills
                .Where(b => b.CreatedAt.Year == currentYear
                         && b.CreatedAt.Month == currentMonth
                         && b.IsPaid)
                .SumAsync(b => b.TotalCost);

            // Last month revenue for comparison
            var lastMonthRevenue = await _context.Bills
                .Where(b => b.CreatedAt.Year == lastMonthYear
                         && b.CreatedAt.Month == lastMonth
                         && b.IsPaid)
                .SumAsync(b => b.TotalCost);

            // Outstanding payments
            var outstandingAmount = await _context.Bills
                .Where(b => !b.IsPaid && b.BillStatus.StatusName != "Cancelled")
                .SumAsync(b => b.PatientPayAmount);

            // Pending payments count
            var pendingPaymentsCount = await _context.Bills
                .CountAsync(b => !b.IsPaid && b.BillStatus.StatusName != "Cancelled");

            // Overdue payments (past due date)
            var overdueAmount = await _context.Bills
                .Where(b => !b.IsPaid
                         && b.BillStatus.StatusName != "Cancelled"
                         && b.DueDate.HasValue
                         && b.DueDate.Value < DateTime.Today)
                .SumAsync(b => b.PatientPayAmount);

            // Revenue trend (last 6 months)
            var revenueTrend = new List<decimal>();
            for (int i = 5; i >= 0; i--)
            {
                var targetMonth = currentMonth - i;
                var targetYear = currentYear;
                if (targetMonth <= 0)
                {
                    targetMonth += 12;
                    targetYear--;
                }

                var monthRevenue = await _context.Bills
                    .Where(b => b.CreatedAt.Year == targetYear
                             && b.CreatedAt.Month == targetMonth
                             && b.IsPaid)
                    .SumAsync(b => b.TotalCost);

                revenueTrend.Add(monthRevenue);
            }

            return new FinancialMetricsData
            {
                CurrentMonthRevenue = currentMonthRevenue,
                LastMonthRevenue = lastMonthRevenue,
                RevenueChangePercent = lastMonthRevenue > 0
                    ? ((currentMonthRevenue - lastMonthRevenue) / lastMonthRevenue) * 100
                    : 0,
                OutstandingAmount = outstandingAmount,
                PendingPaymentsCount = pendingPaymentsCount,
                OverdueAmount = overdueAmount,
                RevenueTrend = revenueTrend
            };
        }

        /// <summary>
        /// Gets appointment analytics for the dashboard
        /// </summary>
        /// <returns>Appointment analytics data</returns>
        public async Task<DashboardAppointmentAnalyticsData> GetAppointmentAnalytics()
        {
            var currentMonth = DateTime.Today.Month;
            var currentYear = DateTime.Today.Year;

            // Today's appointments
            var todayAppointments = await _context.Appointments
                .Include(x=> x.AppointmentStatus)
                .Where(a => a.StartTime >= DateTime.Today && a.StartTime < DateTime.Today.AddDays(1))
                .ToListAsync();

            var totalToday = todayAppointments.Count;
            var completedToday = todayAppointments.Count(a => a.AppointmentStatus.AppointmentStatusTitle_En == "Completed");
            var noShowToday = todayAppointments.Count(a => a.AppointmentStatus.AppointmentStatusTitle_En == "NoShow");
            var cancelledToday = todayAppointments.Count(a => a.AppointmentStatus.AppointmentStatusTitle_En == "Cancelled");

            // Monthly statistics
            var monthlyAppointments = await _context.Appointments
                .Include(x=> x.AppointmentStatus)
                .Where(a => a.StartTime.Year == currentYear
                         && a.StartTime.Month == currentMonth)
                .ToListAsync();

            var totalMonthly = monthlyAppointments.Count;
            var completedMonthly = monthlyAppointments.Count(a => a.AppointmentStatus.AppointmentStatusTitle_En == "Completed");
            var noShowMonthly = monthlyAppointments.Count(a => a.AppointmentStatus.AppointmentStatusTitle_En == "NoShow");
            var cancelledMonthly = monthlyAppointments.Count(a => a.AppointmentStatus.AppointmentStatusTitle_En == "Cancelled");

            // Utilization rate (completed vs total appointments)
            var utilizationRate = totalMonthly > 0 ? (decimal)completedMonthly / totalMonthly * 100 : 0;

            // Peak hours analysis (most common appointment hours)
            var peakHours = await _context.Appointments
                .Where(a => a.StartTime >= DateTime.Today.Date.AddDays(-30))
                .GroupBy(a => a.StartTime.Hour)
                .Select(g => new { Hour = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .Take(3)
                .ToListAsync();

            return new DashboardAppointmentAnalyticsData
            {
                TodayTotalAppointments = totalToday,
                TodayCompletedAppointments = completedToday,
                TodayNoShowAppointments = noShowToday,
                TodayCancelledAppointments = cancelledToday,
                MonthlyTotalAppointments = totalMonthly,
                MonthlyCompletedAppointments = completedMonthly,
                MonthlyNoShowAppointments = noShowMonthly,
                MonthlyCancelledAppointments = cancelledMonthly,
                UtilizationRate = utilizationRate,
                PeakHours = peakHours.Select(p => p.Hour).ToList()
            };
        }

        /// <summary>
        /// Gets patient statistics for the dashboard
        /// </summary>
        /// <returns>Patient statistics data</returns>
        public async Task<PatientStatisticsData> GetPatientStatistics()
        {
            var totalPatients = await _context.Patients.CountAsync();

            // New patients this month
            var currentMonth = DateTime.Today.Month;
            var currentYear = DateTime.Today.Year;
            var newPatientsThisMonth = await _context.Patients
                .CountAsync(p => p.CreatedAt.Year == currentYear && p.CreatedAt.Month == currentMonth);

            // Active patients (had appointment in last 3 months)
            var threeMonthsAgo = DateTime.Today.AddMonths(-3);
            var activePatients = await _context.Patients
                .Where(p => p.Appointments.Any(a => a.CreatedAt >= threeMonthsAgo))
                .CountAsync();

            // Average appointments per patient (last 6 months)
            var sixMonthsAgo = DateTime.Today.AddMonths(-6);
            var appointmentStats = await _context.Appointments
                .Where(a => a.CreatedAt >= sixMonthsAgo)
                .GroupBy(a => a.PatientId)
                .Select(g => new { PatientId = g.Key, AppointmentCount = g.Count() })
                .ToListAsync();

            var averageAppointmentsPerPatient = appointmentStats.Any()
                ? appointmentStats.Average(x => x.AppointmentCount)
                : 0;

            return new PatientStatisticsData
            {
                TotalPatients = totalPatients,
                NewPatientsThisMonth = newPatientsThisMonth,
                ActivePatients = activePatients,
                AverageAppointmentsPerPatient = averageAppointmentsPerPatient
            };
        }
    }

    // Data classes for dashboard metrics
    public class EmployeePerformanceData
    {
        public long EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public int TotalAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public int TotalVisits { get; set; }
        public decimal RevenueGenerated { get; set; }
    }

    public class FinancialMetricsData
    {
        public decimal CurrentMonthRevenue { get; set; }
        public decimal LastMonthRevenue { get; set; }
        public decimal RevenueChangePercent { get; set; }
        public decimal OutstandingAmount { get; set; }
        public int PendingPaymentsCount { get; set; }
        public decimal OverdueAmount { get; set; }
        public List<decimal> RevenueTrend { get; set; } = new();
    }

    public class DashboardAppointmentAnalyticsData
    {
        public int TodayTotalAppointments { get; set; }
        public int TodayCompletedAppointments { get; set; }
        public int TodayNoShowAppointments { get; set; }
        public int TodayCancelledAppointments { get; set; }
        public int MonthlyTotalAppointments { get; set; }
        public int MonthlyCompletedAppointments { get; set; }
        public int MonthlyNoShowAppointments { get; set; }
        public int MonthlyCancelledAppointments { get; set; }
        public decimal UtilizationRate { get; set; }
        public List<int> PeakHours { get; set; } = new();
    }

    public partial class PatientStatisticsData
    {
        public int TotalPatients { get; set; }
        public int NewPatientsThisMonth { get; set; }
        public int ActivePatients { get; set; }
        public double AverageAppointmentsPerPatient { get; set; }
    }
}
