using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class AppointmentStatusControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly AppointmentStatusController _controller;

    public AppointmentStatusControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _controller = new AppointmentStatusController(_context);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithAppointmentStatuses()
    {
        // Arrange
        var status = TestDataBuilder.CreateAppointmentStatus();
        _context.AppointmentStatuses.Add(status);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenStatusExists()
    {
        // Arrange
        var status = TestDataBuilder.CreateAppointmentStatus();
        _context.AppointmentStatuses.Add(status);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Details(status.AppointmentStatusId);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Create Tests

    [Fact]
    public void Create_GET_ReturnsView()
    {
        // Act
        var result = _controller.Create();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Create_POST_ReturnsRedirect_WhenModelIsValid()
    {
        // Arrange
        var status = TestDataBuilder.CreateAppointmentStatus(s =>
        {
            s.AppointmentStatusId = 0; // New status
        });

        // Act
        var result = await _controller.Create(status);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Edit Tests

    [Fact]
    public async Task Edit_GET_ReturnsView_WhenStatusExists()
    {
        // Arrange
        var status = TestDataBuilder.CreateAppointmentStatus();
        _context.AppointmentStatuses.Add(status);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Edit(status.AppointmentStatusId);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Delete Tests

    [Fact]
    public async Task Delete_POST_ReturnsRedirect_WhenStatusHasNoAppointments()
    {
        // Arrange
        var status = TestDataBuilder.CreateAppointmentStatus();
        _context.AppointmentStatuses.Add(status);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Delete(status.AppointmentStatusId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion
}

