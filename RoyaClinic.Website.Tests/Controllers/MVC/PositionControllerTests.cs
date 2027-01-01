using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class PositionControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly PositionController _controller;

    public PositionControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _controller = new PositionController(_context);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithPositions()
    {
        // Arrange
        var clinic = new Clinic
        {
            ClinicId = 1,
            ClinicName = "Test Clinic",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var position = new Position
        {
            Id = 1,
            PositionTitle = "Doctor",
            ClinicId = clinic.ClinicId,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.Clinics.Add(clinic);
        _context.Positions.Add(position);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenPositionExists()
    {
        // Arrange
        var clinic = new Clinic
        {
            ClinicId = 1,
            ClinicName = "Test Clinic",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var position = new Position
        {
            Id = 1,
            PositionTitle = "Doctor",
            ClinicId = clinic.ClinicId,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.Clinics.Add(clinic);
        _context.Positions.Add(position);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Details(position.Id);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Details_ReturnsNotFound_WhenIdIsNull()
    {
        // Act
        var result = await _controller.Details(null);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    #endregion

    #region Create Tests

    [Fact]
    public async Task Create_GET_ReturnsView_WithViewBagData()
    {
        // Arrange
        var clinic = new Clinic
        {
            ClinicId = 1,
            ClinicName = "Test Clinic",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.Clinics.Add(clinic);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Create();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Create_POST_ReturnsRedirect_WhenModelIsValid()
    {
        // Arrange
        var clinic = new Clinic
        {
            ClinicId = 1,
            ClinicName = "Test Clinic",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.Clinics.Add(clinic);
        await _context.SaveChangesAsync();

        var position = new Position
        {
            Id = 0, // New position
            PositionTitle = "Nurse",
            ClinicId = clinic.ClinicId,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };

        // Act
        var result = await _controller.Create(position);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Edit Tests

    [Fact]
    public async Task Edit_GET_ReturnsView_WhenPositionExists()
    {
        // Arrange
        var clinic = new Clinic
        {
            ClinicId = 1,
            ClinicName = "Test Clinic",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var position = new Position
        {
            Id = 1,
            PositionTitle = "Doctor",
            ClinicId = clinic.ClinicId,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.Clinics.Add(clinic);
        _context.Positions.Add(position);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Edit(position.Id);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Edit_POST_ReturnsRedirect_WhenModelIsValid()
    {
        // Arrange
        var clinic = new Clinic
        {
            ClinicId = 1,
            ClinicName = "Test Clinic",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var position = new Position
        {
            Id = 1,
            PositionTitle = "Doctor",
            ClinicId = clinic.ClinicId,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.Clinics.Add(clinic);
        _context.Positions.Add(position);
        await _context.SaveChangesAsync();

        position.PositionTitle = "Updated Position";

        // Act
        var result = await _controller.Edit(position.Id, position);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Delete Tests

    [Fact]
    public async Task Delete_POST_ReturnsRedirect_WhenPositionExists()
    {
        // Arrange
        var clinic = new Clinic
        {
            ClinicId = 1,
            ClinicName = "Test Clinic",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var position = new Position
        {
            Id = 1,
            PositionTitle = "Doctor",
            ClinicId = clinic.ClinicId,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.Clinics.Add(clinic);
        _context.Positions.Add(position);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Delete(position.Id);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion
}

