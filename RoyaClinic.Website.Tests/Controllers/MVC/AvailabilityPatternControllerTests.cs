using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class AvailabilityPatternControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly AvailabilityPatternController _controller;

    public AvailabilityPatternControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _controller = new AvailabilityPatternController(_context);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithAvailabilityPatterns()
    {
        // Arrange
        var pattern = new AvailabilityPattern
        {
            AvailabilityPatternId = 1,
            DayOfWeek = 1,
            StartTime = TimeOnly.FromDateTime(DateTime.Today.AddHours(9)),
            EndTime = TimeOnly.FromDateTime(DateTime.Today.AddHours(17)),
            StartDate = DateOnly.FromDateTime(DateTime.Today),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.AvailabilityPatterns.Add(pattern);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenPatternExists()
    {
        // Arrange
        var pattern = new AvailabilityPattern
        {
            AvailabilityPatternId = 1,
            DayOfWeek = 1,
            StartTime = TimeOnly.FromDateTime(DateTime.Today.AddHours(9)),
            EndTime = TimeOnly.FromDateTime(DateTime.Today.AddHours(17)),
            StartDate = DateOnly.FromDateTime(DateTime.Today),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.AvailabilityPatterns.Add(pattern);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Details(pattern.AvailabilityPatternId);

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
        var pattern = new AvailabilityPattern
        {
            AvailabilityPatternId = 0, // New pattern
            DayOfWeek = 1,
            StartTime = TimeOnly.FromDateTime(DateTime.Today.AddHours(9)),
            EndTime = TimeOnly.FromDateTime(DateTime.Today.AddHours(17)),
            StartDate = DateOnly.FromDateTime(DateTime.Today),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };

        // Act
        var result = await _controller.Create(pattern);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Edit Tests

    [Fact]
    public async Task Edit_GET_ReturnsView_WhenPatternExists()
    {
        // Arrange
        var pattern = new AvailabilityPattern
        {
            AvailabilityPatternId = 1,
            DayOfWeek = 1,
            StartTime = TimeOnly.FromDateTime(DateTime.Today.AddHours(9)),
            EndTime = TimeOnly.FromDateTime(DateTime.Today.AddHours(17)),
            StartDate = DateOnly.FromDateTime(DateTime.Today),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.AvailabilityPatterns.Add(pattern);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Edit(pattern.AvailabilityPatternId);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion
}

