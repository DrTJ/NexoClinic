using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RoyaClinic.Website.Services
{
    public class ReportService
    {
        private readonly ClinicDataContext _context;

        public ReportService(ClinicDataContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Generates financial summary report
        /// </summary>
        /// <param name="startDate">Start date for the report</param>
        /// <param name="endDate">End date for the report</param>
        /// <param name="groupBy">Grouping level: Daily, Weekly, Monthly, Quarterly</param>
        /// <returns>Financial summary data</returns>
        public async Task<List<FinancialSummaryData>> GetFinancialSummary(DateTime startDate, DateTime endDate, string groupBy = "Monthly")
        {
            var query = _context.Set<FinancialSummaryView>()
                .Where(f => f.Date >= startDate.Date && f.Date <= endDate.Date)
                .AsQueryable();

            // Group by the specified level
            IQueryable<FinancialSummaryData> groupedQuery;
            switch (groupBy.ToLower())
            {
                case "daily":
                    groupedQuery = query.GroupBy(f => f.Date)
                        .Select(g => new FinancialSummaryData
                        {
                            Period = g.Key.ToString("yyyy-MM-dd"),
                            TotalRevenue = g.Sum(x => x.TotalRevenue),
                            TotalInsuranceCoverage = g.Sum(x => x.TotalInsuranceCoverage),
                            TotalPatientPayments = g.Sum(x => x.TotalPatientPayments),
                            TotalBills = g.Sum(x => x.TotalBills),
                            PaidBills = g.Sum(x => x.PaidBills),
                            PartialBills = g.Sum(x => x.PartialBills),
                            PendingBills = g.Sum(x => x.PendingBills),
                            CancelledBills = g.Sum(x => x.CancelledBills),
                            OutstandingAmount = g.Sum(x => x.OutstandingAmount),
                            CashPayments = g.Sum(x => x.CashPayments),
                            CardPayments = g.Sum(x => x.CardPayments),
                            BankTransferPayments = g.Sum(x => x.BankTransferPayments),
                            InsurancePayments = g.Sum(x => x.InsurancePayments)
                        });
                    break;

                case "weekly":
                    groupedQuery = query.GroupBy(f => new { f.Year, f.Week })
                        .Select(g => new FinancialSummaryData
                        {
                            Period = $"{g.Key.Year}-W{g.Key.Week:D2}",
                            TotalRevenue = g.Sum(x => x.TotalRevenue),
                            TotalInsuranceCoverage = g.Sum(x => x.TotalInsuranceCoverage),
                            TotalPatientPayments = g.Sum(x => x.TotalPatientPayments),
                            TotalBills = g.Sum(x => x.TotalBills),
                            PaidBills = g.Sum(x => x.PaidBills),
                            PartialBills = g.Sum(x => x.PartialBills),
                            PendingBills = g.Sum(x => x.PendingBills),
                            CancelledBills = g.Sum(x => x.CancelledBills),
                            OutstandingAmount = g.Sum(x => x.OutstandingAmount),
                            CashPayments = g.Sum(x => x.CashPayments),
                            CardPayments = g.Sum(x => x.CardPayments),
                            BankTransferPayments = g.Sum(x => x.BankTransferPayments),
                            InsurancePayments = g.Sum(x => x.InsurancePayments)
                        });
                    break;

                case "quarterly":
                    groupedQuery = query.GroupBy(f => new { f.Year, f.Quarter })
                        .Select(g => new FinancialSummaryData
                        {
                            Period = $"{g.Key.Year}-Q{g.Key.Quarter}",
                            TotalRevenue = g.Sum(x => x.TotalRevenue),
                            TotalInsuranceCoverage = g.Sum(x => x.TotalInsuranceCoverage),
                            TotalPatientPayments = g.Sum(x => x.TotalPatientPayments),
                            TotalBills = g.Sum(x => x.TotalBills),
                            PaidBills = g.Sum(x => x.PaidBills),
                            PartialBills = g.Sum(x => x.PartialBills),
                            PendingBills = g.Sum(x => x.PendingBills),
                            CancelledBills = g.Sum(x => x.CancelledBills),
                            OutstandingAmount = g.Sum(x => x.OutstandingAmount),
                            CashPayments = g.Sum(x => x.CashPayments),
                            CardPayments = g.Sum(x => x.CardPayments),
                            BankTransferPayments = g.Sum(x => x.BankTransferPayments),
                            InsurancePayments = g.Sum(x => x.InsurancePayments)
                        });
                    break;

                default: // monthly
                    groupedQuery = query.GroupBy(f => new { f.Year, f.Month })
                        .Select(g => new FinancialSummaryData
                        {
                            Period = $"{g.Key.Year}-{g.Key.Month:D2}",
                            TotalRevenue = g.Sum(x => x.TotalRevenue),
                            TotalInsuranceCoverage = g.Sum(x => x.TotalInsuranceCoverage),
                            TotalPatientPayments = g.Sum(x => x.TotalPatientPayments),
                            TotalBills = g.Sum(x => x.TotalBills),
                            PaidBills = g.Sum(x => x.PaidBills),
                            PartialBills = g.Sum(x => x.PartialBills),
                            PendingBills = g.Sum(x => x.PendingBills),
                            CancelledBills = g.Sum(x => x.CancelledBills),
                            OutstandingAmount = g.Sum(x => x.OutstandingAmount),
                            CashPayments = g.Sum(x => x.CashPayments),
                            CardPayments = g.Sum(x => x.CardPayments),
                            BankTransferPayments = g.Sum(x => x.BankTransferPayments),
                            InsurancePayments = g.Sum(x => x.InsurancePayments)
                        });
                    break;
            }

            return await groupedQuery.OrderBy(x => x.Period).ToListAsync();
        }

        /// <summary>
        /// Generates appointment analytics report
        /// </summary>
        /// <param name="startDate">Start date for the report</param>
        /// <param name="endDate">End date for the report</param>
        /// <param name="practitionerId">Filter by practitioner (optional)</param>
        /// <param name="serviceId">Filter by service (optional)</param>
        /// <returns>Appointment analytics data</returns>
        public async Task<AppointmentAnalyticsData> GetAppointmentAnalytics(DateTime startDate, DateTime endDate, long? practitionerId = null, long? serviceId = null)
        {
            var query = _context.Set<AppointmentAnalyticsView>()
                .Where(a => a.Date >= startDate.Date && a.Date <= endDate.Date)
                .AsQueryable();

            if (practitionerId.HasValue)
            {
                query = query.Where(a => a.PractitionerId == practitionerId.Value);
            }

            if (serviceId.HasValue)
            {
                query = query.Where(a => a.ServiceId == serviceId.Value);
            }

            var data = await query.ToListAsync();

            return new AppointmentAnalyticsData
            {
                TotalAppointments = data.Sum(x => x.TotalAppointments),
                CompletedAppointments = data.Sum(x => x.CompletedAppointments),
                CancelledAppointments = data.Sum(x => x.CancelledAppointments),
                NoShowAppointments = data.Sum(x => x.NoShowAppointments),
                ScheduledAppointments = data.Sum(x => x.ScheduledAppointments),

                // Calculate rates
                CompletionRate = data.Sum(x => x.TotalAppointments) > 0 ?
                    (decimal)data.Sum(x => x.CompletedAppointments) / data.Sum(x => x.TotalAppointments) * 100 : 0,
                CancellationRate = data.Sum(x => x.TotalAppointments) > 0 ?
                    (decimal)data.Sum(x => x.CancelledAppointments) / data.Sum(x => x.TotalAppointments) * 100 : 0,
                NoShowRate = data.Sum(x => x.TotalAppointments) > 0 ?
                    (decimal)data.Sum(x => x.NoShowAppointments) / data.Sum(x => x.TotalAppointments) * 100 : 0,

                // Hourly distribution
                HourlyDistribution = data.GroupBy(x => x.Hour)
                    .Select(g => new HourlyData { Hour = g.Key, Count = g.Sum(x => x.TotalAppointments) })
                    .OrderBy(x => x.Hour)
                    .ToList(),

                // Daily distribution
                DailyDistribution = data.GroupBy(x => x.DayOfWeek)
                    .Select(g => new DailyData { DayOfWeek = g.Key, Count = g.Sum(x => x.TotalAppointments) })
                    .OrderBy(x => x.DayOfWeek)
                    .ToList(),

                // Practitioner performance
                PractitionerPerformance = data.Where(x => x.PractitionerId.HasValue)
                    .GroupBy(x => new { x.PractitionerId, x.PractitionerName })
                    .Select(g => new PractitionerPerformanceData
                    {
                        PractitionerId = g.Key.PractitionerId.Value,
                        PractitionerName = g.Key.PractitionerName,
                        TotalAppointments = g.Sum(x => x.TotalAppointments),
                        CompletedAppointments = g.Sum(x => x.CompletedAppointments),
                        CompletionRate = g.Sum(x => x.TotalAppointments) > 0 ?
                            (decimal)g.Sum(x => x.CompletedAppointments) / g.Sum(x => x.TotalAppointments) * 100 : 0
                    })
                    .OrderByDescending(x => x.TotalAppointments)
                    .ToList(),

                // Service utilization
                ServiceUtilization = data.Where(x => x.ServiceId.HasValue)
                    .GroupBy(x => new { x.ServiceId, x.ServiceName })
                    .Select(g => new ServiceUtilizationData
                    {
                        ServiceId = g.Key.ServiceId.Value,
                        ServiceName = g.Key.ServiceName,
                        TotalAppointments = g.Sum(x => x.TotalAppointments),
                        CompletedAppointments = g.Sum(x => x.CompletedAppointments),
                        AveragePrice = g.Average(x => x.ServicePrice) ?? 0
                    })
                    .OrderByDescending(x => x.TotalAppointments)
                    .ToList()
            };
        }

        /// <summary>
        /// Generates employee productivity report
        /// </summary>
        /// <param name="startDate">Start date for the report</param>
        /// <param name="endDate">End date for the report</param>
        /// <param name="employeeId">Filter by specific employee (optional)</param>
        /// <returns>Employee productivity data</returns>
        public async Task<List<EmployeeProductivityData>> GetEmployeeProductivity(DateTime startDate, DateTime endDate, long? employeeId = null)
        {
            var query = _context.Set<EmployeeProductivityView>()
                .Where(e => e.Date >= startDate.Date && e.Date <= endDate.Date)
                .AsQueryable();

            if (employeeId.HasValue)
            {
                query = query.Where(e => e.EmployeeId == employeeId.Value);
            }

            var data = await query.ToListAsync();

            return data.GroupBy(x => x.EmployeeId)
                .Select(g => new EmployeeProductivityData
                {
                    EmployeeId = g.Key,
                    EmployeeName = g.First().EmployeeName,
                    Specialization = g.First().Specialization,
                    RoleName = g.First().RoleName,

                    TotalAppointments = g.Sum(x => x.TotalAppointments),
                    CompletedAppointments = g.Sum(x => x.CompletedAppointments),
                    NoShows = g.Sum(x => x.NoShows),

                    TotalVisits = g.Sum(x => x.TotalVisits),
                    TotalVisitMinutes = g.Sum(x => x.TotalVisitMinutes),

                    ServiceRevenue = g.Sum(x => x.ServiceRevenue),
                    BillRevenue = g.Sum(x => x.BillRevenue),

                    UniquePatients = g.Sum(x => x.UniquePatients),

                    AverageRating = g.First().AverageRating,

                    // Calculate derived metrics
                    CompletionRate = g.Sum(x => x.TotalAppointments) > 0 ?
                        (decimal)g.Sum(x => x.CompletedAppointments) / g.Sum(x => x.TotalAppointments) * 100 : 0,

                    RevenuePerAppointment = g.Sum(x => x.TotalAppointments) > 0 ?
                        g.Sum(x => x.ServiceRevenue) / g.Sum(x => x.TotalAppointments) : 0,

                    AppointmentsPerDay = (endDate - startDate).TotalDays > 0 ?
                        (decimal)g.Sum(x => x.TotalAppointments) / (decimal)(endDate - startDate).TotalDays : 0
                })
                .OrderByDescending(x => x.TotalAppointments)
                .ToList();
        }

        /// <summary>
        /// Generates service performance report
        /// </summary>
        /// <param name="startDate">Start date for the report</param>
        /// <param name="endDate">End date for the report</param>
        /// <param name="serviceId">Filter by specific service (optional)</param>
        /// <returns>Service performance data</returns>
        public async Task<List<ServicePerformanceData>> GetServicePerformance(DateTime startDate, DateTime endDate, long? serviceId = null)
        {
            var query = _context.Set<ServicePerformanceView>()
                .Where(s => s.Date >= startDate.Date && s.Date <= endDate.Date)
                .AsQueryable();

            if (serviceId.HasValue)
            {
                query = query.Where(s => s.ServiceId == serviceId.Value);
            }

            var data = await query.ToListAsync();

            return data.GroupBy(x => x.ServiceId)
                .Select(g => new ServicePerformanceData
                {
                    ServiceId = g.Key,
                    ServiceName = g.First().ServiceName,
                    Description = g.First().Description,
                    Price = g.First().Price,
                    DurationMinutes = g.First().DurationMinutes,
                    IsActive = g.First().IsActive,

                    TotalAppointments = g.Sum(x => x.TotalAppointments),
                    CompletedAppointments = g.Sum(x => x.CompletedAppointments),
                    CancelledAppointments = g.Sum(x => x.CancelledAppointments),
                    TotalServicesPerformed = g.Sum(x => x.TotalServicesPerformed),

                    PotentialRevenue = g.Sum(x => x.PotentialRevenue),
                    ActualRevenue = g.Sum(x => x.ActualRevenue),

                    AveragePatientAge = g.Where(x => x.AveragePatientAge.HasValue).Average(x => x.AveragePatientAge) ?? 0,
                    MalePatients = g.Sum(x => x.MalePatients),
                    FemalePatients = g.Sum(x => x.FemalePatients),

                    CancellationRate = g.First().CancellationRate,

                    // Calculate derived metrics
                    CompletionRate = g.Sum(x => x.TotalAppointments) > 0 ?
                        (decimal)g.Sum(x => x.CompletedAppointments) / g.Sum(x => x.TotalAppointments) * 100 : 0,

                    UtilizationRate = g.Sum(x => x.TotalAppointments) > 0 ?
                        (decimal)g.Sum(x => x.CompletedAppointments) / g.Sum(x => x.TotalAppointments) * 100 : 0,

                    RevenuePerService = g.Sum(x => x.TotalServicesPerformed) > 0 ?
                        g.Sum(x => x.ActualRevenue) / g.Sum(x => x.TotalServicesPerformed) : 0
                })
                .OrderByDescending(x => x.TotalAppointments)
                .ToList();
        }

        /// <summary>
        /// Generates patient statistics report
        /// </summary>
        /// <param name="startDate">Start date for the report (optional)</param>
        /// <param name="endDate">End date for the report (optional)</param>
        /// <param name="minVisits">Minimum number of visits filter</param>
        /// <returns>Patient statistics data</returns>
        public async Task<List<PatientStatisticsData>> GetPatientStatistics(DateTime? startDate = null, DateTime? endDate = null, int minVisits = 1)
        {
            var query = _context.Set<PatientStatisticsView>()
                .Where(p => p.TotalVisits >= minVisits)
                .AsQueryable();

            if (startDate.HasValue)
            {
                query = query.Where(p => p.LastVisitDate >= startDate.Value.Date);
            }

            if (endDate.HasValue)
            {
                query = query.Where(p => p.LastVisitDate <= endDate.Value.Date);
            }

            var data = await query.OrderByDescending(x => x.TotalVisits).ToListAsync();

            return data.Select(x => new PatientStatisticsData
            {
                PatientId = x.PatientId,
                PatientName = x.PatientName,
                Age = x.Age ?? 0,
                Gender = x.GenderName,
                PhoneNumber = x.PhoneNumber,
                Email = x.Email,
                InsuranceType = x.InsuranceTypeName,

                TotalVisits = x.TotalVisits,
                TotalAppointments = x.TotalAppointments,
                FirstVisitDate = x.FirstVisitDate,
                LastVisitDate = x.LastVisitDate,
                VisitsPerMonth = x.VisitsPerMonth,

                TotalSpent = x.TotalSpent,
                AverageBillAmount = x.AverageBillAmount,
                HighestBillAmount = x.HighestBillAmount,

                UniqueServicesUsed = x.UniqueServicesUsed,
                ServicesUsed = x.ServicesUsed,

                CompletedAppointments = x.CompletedAppointments,
                CancelledAppointments = x.CancelledAppointments,
                NoShowAppointments = x.NoShowAppointments,
                CancellationRate = x.CancellationRate,

                // Calculate derived metrics
                DaysSinceLastVisit = x.LastVisitDate.HasValue ?
                    (int)(DateTime.Now - x.LastVisitDate.Value).TotalDays : (int?)null,

                VisitFrequency = x.VisitsPerMonth >= 1 ? "High" :
                                x.VisitsPerMonth >= 0.5m ? "Medium" : "Low"
            }).ToList();
        }

        /// <summary>
        /// Gets dashboard summary metrics
        /// </summary>
        /// <returns>Dashboard metrics</returns>
        public async Task<DashboardMetrics> GetDashboardMetrics()
        {
            var today = DateTime.Today;
            var thisMonth = new DateTime(today.Year, today.Month, 1);
            var lastMonth = thisMonth.AddMonths(-1);

            // Get today's appointments
            var todayAppointments = await _context.Appointments
                .Where(a => a.StartTime.Date == today)
                .CountAsync();

            var todayCompletedAppointments = await _context.Appointments
                .Include(a => a.AppointmentStatus)
                .Where(a => a.StartTime.Date == today && a.AppointmentStatus.AppointmentStatusTitle_En == "Completed")
                .CountAsync();

            // Get this month's revenue
            var monthlyRevenue = await _context.Set<FinancialSummaryView>()
                .Where(f => f.Date >= thisMonth && f.Date < thisMonth.AddMonths(1))
                .SumAsync(f => f.TotalRevenue);

            // Get pending bills
            var pendingBills = await _context.Bills
                .Where(b => b.BillStatusId == 0) // Pending
                .CountAsync();

            var outstandingAmount = await _context.Bills
                .Where(b => b.BillStatusId == 0) // Pending
                .SumAsync(b => b.TotalCost - b.InsuranceCoverageAmount);

            // Get active patients
            var activePatients = await _context.Patients
                .Where(p => !p.IsDeleted)
                .CountAsync();

            // Get upcoming appointments
            var upcomingAppointments = await _context.Appointments
                .Include(a => a.Patient)
                .Where(a => a.StartTime > DateTime.Now && a.StartTime <= DateTime.Now.AddDays(7))
                .OrderBy(a => a.StartTime)
                .Take(10)
                .Select(a => new UpcomingAppointmentData
                {
                    AppointmentId = a.AppointmentId,
                    PatientName = $"{a.Patient.FirstName} {a.Patient.LastName}",
                    StartTime = a.StartTime,
                    ServiceName = a.Service.Name
                })
                .ToListAsync();

            return new DashboardMetrics
            {
                TodayAppointments = todayAppointments,
                TodayCompletedAppointments = todayCompletedAppointments,
                MonthlyRevenue = monthlyRevenue,
                PendingBills = pendingBills,
                OutstandingAmount = outstandingAmount,
                ActivePatients = activePatients,
                UpcomingAppointments = upcomingAppointments
            };
        }
    }

    // View Models for raw database views (these should match the view column names)
    public class FinancialSummaryView
    {
        public DateTime Date { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }
        public int Quarter { get; set; }
        public int Week { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal TotalInsuranceCoverage { get; set; }
        public decimal TotalPatientPayments { get; set; }
        public int TotalBills { get; set; }
        public int PaidBills { get; set; }
        public int PartialBills { get; set; }
        public int PendingBills { get; set; }
        public int CancelledBills { get; set; }
        public decimal OutstandingAmount { get; set; }
        public decimal CashPayments { get; set; }
        public decimal CardPayments { get; set; }
        public decimal BankTransferPayments { get; set; }
        public decimal InsurancePayments { get; set; }
    }

    public class AppointmentAnalyticsView
    {
        public DateTime Date { get; set; }
        public int TotalAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public int CancelledAppointments { get; set; }
        public int NoShowAppointments { get; set; }
        public int ScheduledAppointments { get; set; }
        public long? ServiceId { get; set; }
        public string? ServiceName { get; set; }
        public decimal? ServicePrice { get; set; }
        public long? PractitionerId { get; set; }
        public string? PractitionerName { get; set; }
        public int Hour { get; set; }
        public int DayOfWeek { get; set; }
    }

    public class EmployeeProductivityView
    {
        public long EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public int TotalAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public int NoShows { get; set; }
        public int TotalVisits { get; set; }
        public int TotalVisitMinutes { get; set; }
        public decimal ServiceRevenue { get; set; }
        public decimal BillRevenue { get; set; }
        public int UniquePatients { get; set; }
        public decimal AverageRating { get; set; }
    }

    public class ServicePerformanceView
    {
        public long ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public int DurationMinutes { get; set; }
        public bool IsActive { get; set; }
        public DateTime Date { get; set; }
        public int TotalAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public int CancelledAppointments { get; set; }
        public int TotalServicesPerformed { get; set; }
        public decimal PotentialRevenue { get; set; }
        public decimal ActualRevenue { get; set; }
        public double? AveragePatientAge { get; set; }
        public int MalePatients { get; set; }
        public int FemalePatients { get; set; }
        public decimal CancellationRate { get; set; }
    }

    public class PatientStatisticsView
    {
        public long PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public int? Age { get; set; }
        public string? GenderName { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? InsuranceTypeName { get; set; }
        public int TotalVisits { get; set; }
        public int TotalAppointments { get; set; }
        public DateTime? FirstVisitDate { get; set; }
        public DateTime? LastVisitDate { get; set; }
        public decimal VisitsPerMonth { get; set; }
        public decimal TotalSpent { get; set; }
        public decimal AverageBillAmount { get; set; }
        public decimal HighestBillAmount { get; set; }
        public int UniqueServicesUsed { get; set; }
        public string? ServicesUsed { get; set; }
        public int CompletedAppointments { get; set; }
        public int CancelledAppointments { get; set; }
        public int NoShowAppointments { get; set; }
        public decimal CancellationRate { get; set; }
    }

    // Data Transfer Objects for Reports
    public class FinancialSummaryData
    {
        public string Period { get; set; } = string.Empty;
        public decimal TotalRevenue { get; set; }
        public decimal TotalInsuranceCoverage { get; set; }
        public decimal TotalPatientPayments { get; set; }
        public int TotalBills { get; set; }
        public int PaidBills { get; set; }
        public int PartialBills { get; set; }
        public int PendingBills { get; set; }
        public int CancelledBills { get; set; }
        public decimal OutstandingAmount { get; set; }
        public decimal CashPayments { get; set; }
        public decimal CardPayments { get; set; }
        public decimal BankTransferPayments { get; set; }
        public decimal InsurancePayments { get; set; }
    }

    public class AppointmentAnalyticsData
    {
        public int TotalAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public int CancelledAppointments { get; set; }
        public int NoShowAppointments { get; set; }
        public int ScheduledAppointments { get; set; }
        public decimal CompletionRate { get; set; }
        public decimal CancellationRate { get; set; }
        public decimal NoShowRate { get; set; }
        public List<HourlyData> HourlyDistribution { get; set; } = new List<HourlyData>();
        public List<DailyData> DailyDistribution { get; set; } = new List<DailyData>();
        public List<PractitionerPerformanceData> PractitionerPerformance { get; set; } = new List<PractitionerPerformanceData>();
        public List<ServiceUtilizationData> ServiceUtilization { get; set; } = new List<ServiceUtilizationData>();
    }

    public class HourlyData
    {
        public int Hour { get; set; }
        public int Count { get; set; }
    }

    public class DailyData
    {
        public int DayOfWeek { get; set; }
        public int Count { get; set; }
    }

    public class PractitionerPerformanceData
    {
        public long PractitionerId { get; set; }
        public string PractitionerName { get; set; } = string.Empty;
        public int TotalAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public decimal CompletionRate { get; set; }
    }

    public class ServiceUtilizationData
    {
        public long ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public int TotalAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public decimal AveragePrice { get; set; }
    }

    public class EmployeeProductivityData
    {
        public long EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public int TotalAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public int NoShows { get; set; }
        public int TotalVisits { get; set; }
        public int TotalVisitMinutes { get; set; }
        public decimal ServiceRevenue { get; set; }
        public decimal BillRevenue { get; set; }
        public int UniquePatients { get; set; }
        public decimal AverageRating { get; set; }
        public decimal CompletionRate { get; set; }
        public decimal RevenuePerAppointment { get; set; }
        public decimal AppointmentsPerDay { get; set; }
    }

    public class ServicePerformanceData
    {
        public long ServiceId { get; set; }
        public string ServiceName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public int DurationMinutes { get; set; }
        public bool IsActive { get; set; }
        public int TotalAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public int CancelledAppointments { get; set; }
        public int TotalServicesPerformed { get; set; }
        public decimal PotentialRevenue { get; set; }
        public decimal ActualRevenue { get; set; }
        public double AveragePatientAge { get; set; }
        public int MalePatients { get; set; }
        public int FemalePatients { get; set; }
        public decimal CancellationRate { get; set; }
        public decimal CompletionRate { get; set; }
        public decimal UtilizationRate { get; set; }
        public decimal RevenuePerService { get; set; }
    }

    public partial class PatientStatisticsData
    {
        public long PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public int Age { get; set; }
        public string? Gender { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Email { get; set; }
        public string? InsuranceType { get; set; }
        public int TotalVisits { get; set; }
        public int TotalAppointments { get; set; }
        public DateTime? FirstVisitDate { get; set; }
        public DateTime? LastVisitDate { get; set; }
        public decimal VisitsPerMonth { get; set; }
        public decimal TotalSpent { get; set; }
        public decimal AverageBillAmount { get; set; }
        public decimal HighestBillAmount { get; set; }
        public int UniqueServicesUsed { get; set; }
        public string? ServicesUsed { get; set; }
        public int CompletedAppointments { get; set; }
        public int CancelledAppointments { get; set; }
        public int NoShowAppointments { get; set; }
        public decimal CancellationRate { get; set; }
        public int? DaysSinceLastVisit { get; set; }
        public string VisitFrequency { get; set; } = string.Empty;
    }

    public class DashboardMetrics
    {
        public int TodayAppointments { get; set; }
        public int TodayCompletedAppointments { get; set; }
        public decimal MonthlyRevenue { get; set; }
        public int PendingBills { get; set; }
        public decimal OutstandingAmount { get; set; }
        public int ActivePatients { get; set; }
        public List<UpcomingAppointmentData> UpcomingAppointments { get; set; } = new List<UpcomingAppointmentData>();
    }

    public class UpcomingAppointmentData
    {
        public long AppointmentId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public string? ServiceName { get; set; }
    }
}
