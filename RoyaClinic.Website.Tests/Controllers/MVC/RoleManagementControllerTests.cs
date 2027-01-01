using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class RoleManagementControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<UserManager<AspNetUser>> _mockUserManager;
    private readonly Mock<RoleManager<AspNetRole>> _mockRoleManager;
    private readonly RoleManagementController _controller;

    public RoleManagementControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockUserManager = ControllerTestHelpers.CreateMockUserManager();
        _mockRoleManager = ControllerTestHelpers.CreateMockRoleManager();
        _controller = new RoleManagementController(_mockUserManager.Object, _mockRoleManager.Object, _context);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithUsers()
    {
        // Arrange
        var users = new List<AspNetUser>
        {
            TestDataBuilder.CreateAspNetUser()
        };
        var usersQueryable = users.AsQueryable();
        _mockUserManager.Setup(x => x.Users).Returns(usersQueryable);
        _mockUserManager.Setup(x => x.GetRolesAsync(It.IsAny<AspNetUser>()))
            .ReturnsAsync(new List<string>());

        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenUserExists()
    {
        // Arrange
        var user = TestDataBuilder.CreateAspNetUser();
        _mockUserManager.Setup(x => x.FindByIdAsync(It.IsAny<string>()))
            .ReturnsAsync(user);
        _mockUserManager.Setup(x => x.GetRolesAsync(It.IsAny<AspNetUser>()))
            .ReturnsAsync(new List<string>());

        // Act
        var result = await _controller.Details(user.Id.ToString());

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Details_ReturnsNotFound_WhenIdIsNull()
    {
        // Act
        var result = await _controller.Details(null!);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    #endregion
}

