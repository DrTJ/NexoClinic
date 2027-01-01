using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Services;

public class DashboardServiceTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly DashboardService _service;

    public DashboardServiceTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _service = new DashboardService(_context);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region GetUpcomingAppointments Tests

    [Fact]
    public async Task GetUpcomingAppointments_ReturnsAppointmentsWithinDaysAhead()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        var status = _context.AppointmentStatuses.First(s => s.AppointmentStatusTitle_En == "Scheduled");
        
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var appointment1 = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = DateTime.UtcNow.AddDays(2);
            a.AppointmentStatusId = status.AppointmentStatusId;
        });
        
        var appointment2 = TestDataBuilder.CreateAppointment(a =>
        {
            a.AppointmentId = 2;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = DateTime.UtcNow.AddDays(10);
            a.AppointmentStatusId = status.AppointmentStatusId;
        });

        _context.Appointments.Add(appointment1);
        _context.Appointments.Add(appointment2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetUpcomingAppointments(7);

        // Assert
        result.Should().HaveCount(1);
        result[0].AppointmentId.Should().Be(appointment1.AppointmentId);
    }

    [Fact]
    public async Task GetUpcomingAppointments_ExcludesCancelledAppointments()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        var cancelledStatus = _context.AppointmentStatuses.First(s => s.AppointmentStatusTitle_En == "Cancelled");
        
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = DateTime.UtcNow.AddDays(2);
            a.AppointmentStatusId = cancelledStatus.AppointmentStatusId;
        });

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetUpcomingAppointments(7);

        // Assert
        result.Should().NotContain(a => a.AppointmentId == appointment.AppointmentId);
    }

    #endregion

    #region GetPendingPayments Tests

    [Fact]
    public async Task GetPendingPayments_ReturnsUnpaidBills()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var pendingStatus = _context.BillStatuses.First(s => s.BillStatusTitle_En == "Pending");
        
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var unpaidBill = TestDataBuilder.CreateBill(b =>
        {
            b.PatientId = patient.PatientId;
            b.ServiceId = service.ServiceId;
            b.IsPaid = false;
            b.BillStatusId = pendingStatus.BillStatusId;
        });

        var paidBill = TestDataBuilder.CreateBill(b =>
        {
            b.Id = 2;
            b.PatientId = patient.PatientId;
            b.ServiceId = service.ServiceId;
            b.IsPaid = true;
            b.BillStatusId = pendingStatus.BillStatusId;
        });

        _context.Bills.Add(unpaidBill);
        _context.Bills.Add(paidBill);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetPendingPayments();

        // Assert
        result.Should().HaveCount(1);
        result[0].Id.Should().Be(unpaidBill.Id);
    }

    #endregion

    #region GetEmployeePerformanceData Tests

    [Fact]
    public async Task GetEmployeePerformanceData_CalculatesPerformanceMetrics()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee(e => e.IsActive = true);
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var completedStatus = _context.AppointmentStatuses.First(s => s.AppointmentStatusTitle_En == "Completed");
        
        _context.Employees.Add(employee);
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = DateTime.UtcNow;
            a.AppointmentStatusId = completedStatus.AppointmentStatusId;
        });

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetEmployeePerformanceData();

        // Assert
        result.Should().NotBeEmpty();
        var employeeData = result.FirstOrDefault(e => e.EmployeeId == employee.EmployeeId);
        employeeData.Should().NotBeNull();
        employeeData!.TotalAppointments.Should().BeGreaterThan(0);
    }

    #endregion

    #region GetFinancialMetrics Tests

    [Fact]
    public async Task GetFinancialMetrics_CalculatesRevenueMetrics()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var paidStatus = _context.BillStatuses.First(s => s.BillStatusTitle_En == "Paid");
        
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var paidBill = TestDataBuilder.CreateBill(b =>
        {
            b.PatientId = patient.PatientId;
            b.ServiceId = service.ServiceId;
            b.IsPaid = true;
            b.TotalCost = 100000m;
            b.CreatedAt = DateTime.UtcNow;
            b.BillStatusId = paidStatus.BillStatusId;
        });

        var unpaidBill = TestDataBuilder.CreateBill(b =>
        {
            b.Id = 2;
            b.PatientId = patient.PatientId;
            b.ServiceId = service.ServiceId;
            b.IsPaid = false;
            b.TotalCost = 50000m;
            b.PatientPayAmount = 50000m;
            b.CreatedAt = DateTime.UtcNow;
        });

        _context.Bills.Add(paidBill);
        _context.Bills.Add(unpaidBill);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetFinancialMetrics();

        // Assert
        result.Should().NotBeNull();
        result.CurrentMonthRevenue.Should().BeGreaterThan(0);
        result.OutstandingAmount.Should().BeGreaterThan(0);
        result.PendingPaymentsCount.Should().BeGreaterThan(0);
    }

    #endregion

    #region GetAppointmentAnalytics Tests

    [Fact]
    public async Task GetAppointmentAnalytics_CalculatesAnalytics()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        var completedStatus = _context.AppointmentStatuses.First(s => s.AppointmentStatusTitle_En == "Completed");
        var cancelledStatus = _context.AppointmentStatuses.First(s => s.AppointmentStatusTitle_En == "Cancelled");
        
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var completedAppointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = DateTime.UtcNow;
            a.AppointmentStatusId = completedStatus.AppointmentStatusId;
        });

        var cancelledAppointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.AppointmentId = 2;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = DateTime.UtcNow;
            a.AppointmentStatusId = cancelledStatus.AppointmentStatusId;
        });

        _context.Appointments.Add(completedAppointment);
        _context.Appointments.Add(cancelledAppointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAppointmentAnalytics();

        // Assert
        result.Should().NotBeNull();
        result.MonthlyTotalAppointments.Should().BeGreaterThan(0);
    }

    #endregion

    #region GetPatientStatistics Tests

    [Fact]
    public async Task GetPatientStatistics_CalculatesPatientStats()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetPatientStatistics();

        // Assert
        result.Should().NotBeNull();
        result.TotalPatients.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task GetPatientStatistics_CalculatesNewPatientsThisMonth()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => p.CreatedAt = DateTime.UtcNow);
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetPatientStatistics();

        // Assert
        result.NewPatientsThisMonth.Should().BeGreaterThan(0);
    }

    #endregion
}

