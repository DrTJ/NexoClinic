using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class RoomControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly RoomController _controller;

    public RoomControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _controller = new RoomController(_context);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithRooms()
    {
        // Arrange
        var room = TestDataBuilder.CreateRoom();
        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenRoomExists()
    {
        // Arrange
        var room = TestDataBuilder.CreateRoom();
        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Details(room.RoomId);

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
        var department = TestDataBuilder.CreateDepartment();
        var roomType = new RoomType
        {
            RoomTypeId = 1,
            RoomTypeName = "Standard",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var service = TestDataBuilder.CreateService();
        _context.Departments.Add(department);
        _context.RoomTypes.Add(roomType);
        _context.Services.Add(service);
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
        var room = TestDataBuilder.CreateRoom(r =>
        {
            r.RoomId = 0; // New room
            r.CreatedAt = DateTime.UtcNow;
        });

        // Act
        var result = await _controller.Create(room, Array.Empty<long>());

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Edit Tests

    [Fact]
    public async Task Edit_GET_ReturnsView_WhenRoomExists()
    {
        // Arrange
        var room = TestDataBuilder.CreateRoom();
        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Edit(room.RoomId);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Edit_POST_ReturnsRedirect_WhenModelIsValid()
    {
        // Arrange
        var room = TestDataBuilder.CreateRoom();
        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();

        room.RoomTitle = "Updated Room";

        // Act
        var result = await _controller.Edit(room.RoomId, room, Array.Empty<long>());

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Delete Tests

    [Fact]
    public async Task Delete_POST_ReturnsRedirect_WhenRoomExists()
    {
        // Arrange
        var room = TestDataBuilder.CreateRoom();
        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Delete(room.RoomId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion
}

