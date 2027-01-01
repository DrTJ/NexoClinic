using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Services;

public class ReportServiceTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly ReportService _service;

    public ReportServiceTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _service = new ReportService(_context);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region GetFinancialSummary Tests

    [Fact]
    public async Task GetFinancialSummary_ReturnsData_WhenGroupedByMonthly()
    {
        // Arrange
        var startDate = DateTime.UtcNow.AddMonths(-1);
        var endDate = DateTime.UtcNow;

        // Act
        var result = await _service.GetFinancialSummary(startDate, endDate, "Monthly");

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public async Task GetFinancialSummary_ReturnsData_WhenGroupedByDaily()
    {
        // Arrange
        var startDate = DateTime.UtcNow.AddDays(-7);
        var endDate = DateTime.UtcNow;

        // Act
        var result = await _service.GetFinancialSummary(startDate, endDate, "Daily");

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public async Task GetFinancialSummary_ReturnsData_WhenGroupedByWeekly()
    {
        // Arrange
        var startDate = DateTime.UtcNow.AddDays(-30);
        var endDate = DateTime.UtcNow;

        // Act
        var result = await _service.GetFinancialSummary(startDate, endDate, "Weekly");

        // Assert
        result.Should().NotBeNull();
    }

    #endregion

    #region GetAppointmentAnalytics Tests

    [Fact]
    public async Task GetAppointmentAnalytics_ReturnsAnalytics()
    {
        // Arrange
        var startDate = DateTime.UtcNow.AddDays(-30);
        var endDate = DateTime.UtcNow;

        // Act
        var result = await _service.GetAppointmentAnalytics(startDate, endDate);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public async Task GetAppointmentAnalytics_FiltersByPractitioner()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        _context.Employees.Add(employee);
        await _context.SaveChangesAsync();

        var startDate = DateTime.UtcNow.AddDays(-30);
        var endDate = DateTime.UtcNow;

        // Act
        var result = await _service.GetAppointmentAnalytics(startDate, endDate, practitionerId: employee.EmployeeId);

        // Assert
        result.Should().NotBeNull();
    }

    #endregion

    #region GetEmployeeProductivity Tests

    [Fact]
    public async Task GetEmployeeProductivity_ReturnsProductivityData()
    {
        // Arrange
        var startDate = DateTime.UtcNow.AddDays(-30);
        var endDate = DateTime.UtcNow;

        // Act
        var result = await _service.GetEmployeeProductivity(startDate, endDate);

        // Assert
        result.Should().NotBeNull();
    }

    #endregion

    #region GetServicePerformance Tests

    [Fact]
    public async Task GetServicePerformance_ReturnsPerformanceData()
    {
        // Arrange
        var startDate = DateTime.UtcNow.AddDays(-30);
        var endDate = DateTime.UtcNow;

        // Act
        var result = await _service.GetServicePerformance(startDate, endDate);

        // Assert
        result.Should().NotBeNull();
    }

    #endregion

    #region GetPatientStatistics Tests

    [Fact]
    public async Task GetPatientStatistics_ReturnsStatistics()
    {
        // Act
        var result = await _service.GetPatientStatistics();

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public async Task GetPatientStatistics_FiltersByMinVisits()
    {
        // Act
        var result = await _service.GetPatientStatistics(minVisits: 2);

        // Assert
        result.Should().NotBeNull();
    }

    #endregion

    #region GetDashboardMetrics Tests

    [Fact]
    public async Task GetDashboardMetrics_ReturnsMetrics()
    {
        // Act
        var result = await _service.GetDashboardMetrics();

        // Assert
        result.Should().NotBeNull();
    }

    #endregion
}

