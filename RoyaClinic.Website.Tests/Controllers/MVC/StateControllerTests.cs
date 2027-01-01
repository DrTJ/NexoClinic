using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class StateControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly StateController _controller;

    public StateControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _controller = new StateController(_context);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithStates()
    {
        // Arrange
        var state = TestDataBuilder.CreateState();
        _context.States.Add(state);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as List<State>;
        model.Should().NotBeNull();
        model!.Should().HaveCount(1);
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenStateExists()
    {
        // Arrange
        var state = TestDataBuilder.CreateState();
        _context.States.Add(state);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Details(state.StateId);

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
        var state = TestDataBuilder.CreateState(s =>
        {
            s.StateId = 0; // New state
            s.CreatedAt = DateTime.UtcNow;
        });

        // Act
        var result = await _controller.Create(state);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Edit Tests

    [Fact]
    public async Task Edit_GET_ReturnsView_WhenStateExists()
    {
        // Arrange
        var state = TestDataBuilder.CreateState();
        _context.States.Add(state);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Edit(state.StateId);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Edit_POST_ReturnsRedirect_WhenModelIsValid()
    {
        // Arrange
        var state = TestDataBuilder.CreateState();
        _context.States.Add(state);
        await _context.SaveChangesAsync();

        state.StateName = "Updated State";

        // Act
        var result = await _controller.Edit(state.StateId, state);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Delete Tests

    [Fact]
    public async Task Delete_POST_ReturnsRedirect_WhenStateExists()
    {
        // Arrange
        var state = TestDataBuilder.CreateState();
        _context.States.Add(state);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Delete(state.StateId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion
}

