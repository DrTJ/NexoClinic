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

public class RoleControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<RoleManager<AspNetRole>> _mockRoleManager;
    private readonly Mock<UserManager<AspNetUser>> _mockUserManager;
    private readonly RoleController _controller;

    public RoleControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockRoleManager = ControllerTestHelpers.CreateMockRoleManager();
        _mockUserManager = ControllerTestHelpers.CreateMockUserManager();
        _controller = new RoleController(_mockRoleManager.Object, _mockUserManager.Object, _context);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithRoles()
    {
        // Arrange
        var roles = new List<AspNetRole>
        {
            new AspNetRole { Id = 1, Name = "Admin", NormalizedName = "ADMIN" }
        };
        var rolesQueryable = roles.AsQueryable();
        _mockRoleManager.Setup(x => x.Roles).Returns(rolesQueryable);
        _mockUserManager.Setup(x => x.GetUsersInRoleAsync(It.IsAny<string>()))
            .ReturnsAsync(new List<AspNetUser>());

        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenRoleExists()
    {
        // Arrange
        var role = new AspNetRole { Id = 1, Name = "Admin", NormalizedName = "ADMIN" };
        _mockRoleManager.Setup(x => x.FindByIdAsync(It.IsAny<string>()))
            .ReturnsAsync(role);
        _mockUserManager.Setup(x => x.GetUsersInRoleAsync(It.IsAny<string>()))
            .ReturnsAsync(new List<AspNetUser>());
        _mockRoleManager.Setup(x => x.GetClaimsAsync(It.IsAny<AspNetRole>()))
            .ReturnsAsync(new List<System.Security.Claims.Claim>());

        // Act
        var result = await _controller.Details(role.Id);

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
}

