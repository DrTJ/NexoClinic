using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class ClinicControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly ClinicController _controller;

    public ClinicControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _controller = new ClinicController(_context);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithClinics()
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
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as List<Clinic>;
        model.Should().NotBeNull();
        model!.Should().HaveCount(1);
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenClinicExists()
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
        var result = await _controller.Details(clinic.ClinicId);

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
        var clinic = new Clinic
        {
            ClinicId = 0, // New clinic
            ClinicName = "New Clinic",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };

        // Act
        var result = await _controller.Create(clinic);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Edit Tests

    [Fact]
    public async Task Edit_GET_ReturnsView_WhenClinicExists()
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
        var result = await _controller.Edit(clinic.ClinicId);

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
        _context.Clinics.Add(clinic);
        await _context.SaveChangesAsync();

        clinic.ClinicName = "Updated Clinic";

        // Act
        var result = await _controller.Edit(clinic.ClinicId, clinic);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Delete Tests

    [Fact]
    public async Task Delete_POST_ReturnsRedirect_WhenClinicExists()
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
        var result = await _controller.Delete(clinic.ClinicId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion
}

