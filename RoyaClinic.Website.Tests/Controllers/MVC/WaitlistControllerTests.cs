using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class WaitlistControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<AppointmentService> _mockAppointmentService;
    private readonly WaitlistController _controller;

    public WaitlistControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockAppointmentService = new Mock<AppointmentService>(
            _context,
            Mock.Of<ILogger<AppointmentService>>(),
            Mock.Of<AuditService>());
        _controller = new WaitlistController(_context, _mockAppointmentService.Object);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithWaitlists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var waitlist = TestDataBuilder.CreateWaitlist(w =>
        {
            w.PatientId = patient.PatientId;
            w.ServiceId = service.ServiceId;
        });
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.Waitlists.Add(waitlist);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Index_AppliesStatusFilter()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var waitlist = TestDataBuilder.CreateWaitlist(w =>
        {
            w.PatientId = patient.PatientId;
            w.ServiceId = service.ServiceId;
            w.Status = "Active";
        });
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.Waitlists.Add(waitlist);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Index(statusFilter: "Active");

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenWaitlistExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var waitlist = TestDataBuilder.CreateWaitlist(w =>
        {
            w.PatientId = patient.PatientId;
            w.ServiceId = service.ServiceId;
        });
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.Waitlists.Add(waitlist);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Details(waitlist.WaitlistId);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Details_ReturnsNotFound_WhenWaitlistDoesNotExist()
    {
        // Act
        var result = await _controller.Details(999);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    #endregion

    #region ProcessWaitlist Tests

    [Fact]
    public async Task ProcessWaitlist_ReturnsRedirect_WhenSuccessful()
    {
        // Arrange
        _mockAppointmentService.Setup(x => x.ProcessWaitlist(It.IsAny<int>()))
            .ReturnsAsync(new List<long> { 1, 2 });

        // Act
        var result = await _controller.ProcessWaitlist();

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion
}

