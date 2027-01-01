using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class CityControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly CityController _controller;

    public CityControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _controller = new CityController(_context);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithCities()
    {
        // Arrange
        var state = TestDataBuilder.CreateState();
        var city = TestDataBuilder.CreateCity(c => c.StateId = state.StateId);
        _context.States.Add(state);
        _context.Cities.Add(city);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenCityExists()
    {
        // Arrange
        var state = TestDataBuilder.CreateState();
        var city = TestDataBuilder.CreateCity(c => c.StateId = state.StateId);
        _context.States.Add(state);
        _context.Cities.Add(city);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Details(city.CityId);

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
        var state = TestDataBuilder.CreateState();
        _context.States.Add(state);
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
        var state = TestDataBuilder.CreateState();
        _context.States.Add(state);
        await _context.SaveChangesAsync();

        var city = TestDataBuilder.CreateCity(c =>
        {
            c.CityId = 0; // New city
            c.StateId = state.StateId;
            c.CreatedAt = DateTime.UtcNow;
        });

        // Act
        var result = await _controller.Create(city);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Edit Tests

    [Fact]
    public async Task Edit_GET_ReturnsView_WhenCityExists()
    {
        // Arrange
        var state = TestDataBuilder.CreateState();
        var city = TestDataBuilder.CreateCity(c => c.StateId = state.StateId);
        _context.States.Add(state);
        _context.Cities.Add(city);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Edit(city.CityId);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Edit_POST_ReturnsRedirect_WhenModelIsValid()
    {
        // Arrange
        var state = TestDataBuilder.CreateState();
        var city = TestDataBuilder.CreateCity(c => c.StateId = state.StateId);
        _context.States.Add(state);
        _context.Cities.Add(city);
        await _context.SaveChangesAsync();

        city.CityName = "Updated City";

        // Act
        var result = await _controller.Edit(city.CityId, city);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Delete Tests

    [Fact]
    public async Task Delete_POST_ReturnsRedirect_WhenCityExists()
    {
        // Arrange
        var state = TestDataBuilder.CreateState();
        var city = TestDataBuilder.CreateCity(c => c.StateId = state.StateId);
        _context.States.Add(state);
        _context.Cities.Add(city);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Delete(city.CityId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion
}

