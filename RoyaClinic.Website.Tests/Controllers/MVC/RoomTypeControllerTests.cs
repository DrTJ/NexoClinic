using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class RoomTypeControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly RoomTypeController _controller;

    public RoomTypeControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _controller = new RoomTypeController(_context);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithRoomTypes()
    {
        // Arrange
        var roomType = new RoomType
        {
            RoomTypeId = 1,
            RoomTypeName = "Standard",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.RoomTypes.Add(roomType);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenRoomTypeExists()
    {
        // Arrange
        var roomType = new RoomType
        {
            RoomTypeId = 1,
            RoomTypeName = "Standard",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.RoomTypes.Add(roomType);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Details(roomType.RoomTypeId);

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
        var roomType = new RoomType
        {
            RoomTypeId = 0, // New room type
            RoomTypeName = "VIP",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };

        // Act
        var result = await _controller.Create(roomType);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Edit Tests

    [Fact]
    public async Task Edit_GET_ReturnsView_WhenRoomTypeExists()
    {
        // Arrange
        var roomType = new RoomType
        {
            RoomTypeId = 1,
            RoomTypeName = "Standard",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.RoomTypes.Add(roomType);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Edit(roomType.RoomTypeId);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Delete Tests

    [Fact]
    public async Task Delete_POST_ReturnsRedirect_WhenRoomTypeHasNoRooms()
    {
        // Arrange
        var roomType = new RoomType
        {
            RoomTypeId = 1,
            RoomTypeName = "Standard",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.RoomTypes.Add(roomType);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Delete(roomType.RoomTypeId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion
}

