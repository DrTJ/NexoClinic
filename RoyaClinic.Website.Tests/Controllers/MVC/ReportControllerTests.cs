using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class ReportControllerTests
{
    private readonly Mock<ReportService> _mockReportService;
    private readonly ReportController _controller;

    public ReportControllerTests()
    {
        _mockReportService = new Mock<ReportService>(Mock.Of<ClinicDataContext>());
        _controller = new ReportController(_mockReportService.Object);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    #region Index Tests

    [Fact]
    public void Index_ReturnsView()
    {
        // Act
        var result = _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Financial Tests

    [Fact]
    public async Task Financial_ReturnsView_WithDefaultDates()
    {
        // Arrange
        _mockReportService.Setup(x => x.GetFinancialSummary(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<string>()))
            .ReturnsAsync(new Website.Models.FinancialSummaryViewModel());

        // Act
        var result = await _controller.Financial();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Financial_ReturnsView_WithCustomDates()
    {
        // Arrange
        _mockReportService.Setup(x => x.GetFinancialSummary(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<string>()))
            .ReturnsAsync(new Website.Models.FinancialSummaryViewModel());

        // Act
        var result = await _controller.Financial(DateTime.Today.AddMonths(-1), DateTime.Today);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region AppointmentAnalytics Tests

    [Fact]
    public async Task AppointmentAnalytics_ReturnsView_WithDefaultDates()
    {
        // Arrange
        _mockReportService.Setup(x => x.GetAppointmentAnalytics(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<long?>(), It.IsAny<long?>()))
            .ReturnsAsync(new Website.Models.AppointmentAnalyticsViewModel());

        // Act
        var result = await _controller.AppointmentAnalytics();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region EmployeeProductivity Tests

    [Fact]
    public async Task EmployeeProductivity_ReturnsView_WithDefaultDates()
    {
        // Arrange
        _mockReportService.Setup(x => x.GetEmployeeProductivity(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<long?>()))
            .ReturnsAsync(new List<Website.Models.EmployeeProductivityViewModel>());

        // Act
        var result = await _controller.EmployeeProductivity();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region ServicePerformance Tests

    [Fact]
    public async Task ServicePerformance_ReturnsView_WithDefaultDates()
    {
        // Arrange
        _mockReportService.Setup(x => x.GetServicePerformance(It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<long?>()))
            .ReturnsAsync(new List<Website.Models.ServicePerformanceViewModel>());

        // Act
        var result = await _controller.ServicePerformance();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion
}

