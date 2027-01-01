using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Moq;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Services;
using System.Security.Claims;
using Xunit;

namespace RoyaClinic.Website.Tests.Services;

public class PermissionServiceTests
{
    private readonly Mock<IHttpContextAccessor> _mockHttpContextAccessor;
    private readonly Mock<UserManager<AspNetUser>> _mockUserManager;
    private readonly PermissionService _service;

    public PermissionServiceTests()
    {
        _mockHttpContextAccessor = new Mock<IHttpContextAccessor>();
        var userStore = new Mock<IUserStore<AspNetUser>>();
        _mockUserManager = new Mock<UserManager<AspNetUser>>(
            userStore.Object, null!, null!, null!, null!, null!, null!, null!, null!);
        _service = new PermissionService(_mockHttpContextAccessor.Object, _mockUserManager.Object);
    }

    #region GetCurrentUserId Tests

    [Fact]
    public void GetCurrentUserId_ReturnsUserId_WhenAuthenticated()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, "123")
        };
        var identity = new ClaimsIdentity(claims, "Test");
        httpContext.User = new ClaimsPrincipal(identity);
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _service.GetCurrentUserId();

        // Assert
        result.Should().Be(123);
    }

    [Fact]
    public void GetCurrentUserId_ReturnsNull_WhenNotAuthenticated()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _service.GetCurrentUserId();

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region HasRoleAsync Tests

    [Fact]
    public async Task HasRoleAsync_ReturnsTrue_WhenUserHasRole()
    {
        // Arrange
        var user = TestDataBuilder.CreateAspNetUser();
        var httpContext = new DefaultHttpContext();
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())
        };
        var identity = new ClaimsIdentity(claims, "Test");
        httpContext.User = new ClaimsPrincipal(identity);
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        _mockUserManager.Setup(x => x.FindByIdAsync(user.Id.ToString()))
            .ReturnsAsync(user);
        _mockUserManager.Setup(x => x.IsInRoleAsync(user, "Admin"))
            .ReturnsAsync(true);

        // Act
        var result = await _service.HasRoleAsync("Admin");

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task HasRoleAsync_ReturnsFalse_WhenUserDoesNotHaveRole()
    {
        // Arrange
        var user = TestDataBuilder.CreateAspNetUser();
        var httpContext = new DefaultHttpContext();
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())
        };
        var identity = new ClaimsIdentity(claims, "Test");
        httpContext.User = new ClaimsPrincipal(identity);
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        _mockUserManager.Setup(x => x.FindByIdAsync(user.Id.ToString()))
            .ReturnsAsync(user);
        _mockUserManager.Setup(x => x.IsInRoleAsync(user, "Admin"))
            .ReturnsAsync(false);

        // Act
        var result = await _service.HasRoleAsync("Admin");

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region IsAdminAsync Tests

    [Fact]
    public async Task IsAdminAsync_ReturnsTrue_WhenUserIsAdmin()
    {
        // Arrange
        var user = TestDataBuilder.CreateAspNetUser();
        var httpContext = new DefaultHttpContext();
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())
        };
        var identity = new ClaimsIdentity(claims, "Test");
        httpContext.User = new ClaimsPrincipal(identity);
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        _mockUserManager.Setup(x => x.FindByIdAsync(user.Id.ToString()))
            .ReturnsAsync(user);
        _mockUserManager.Setup(x => x.IsInRoleAsync(user, AuthorizationConstants.AdminRole))
            .ReturnsAsync(true);

        // Act
        var result = await _service.IsAdminAsync();

        // Assert
        result.Should().BeTrue();
    }

    #endregion

    #region HasPermission Tests

    [Fact]
    public void HasPermission_ReturnsTrue_WhenUserHasClaim()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        var claims = new List<Claim>
        {
            new Claim("Permission", "ManagePatients")
        };
        var identity = new ClaimsIdentity(claims, "Test");
        httpContext.User = new ClaimsPrincipal(identity);
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _service.HasPermission("ManagePatients");

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void HasPermission_ReturnsFalse_WhenUserDoesNotHaveClaim()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _service.HasPermission("ManagePatients");

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region CanManagePatients Tests

    [Fact]
    public void CanManagePatients_ReturnsTrue_WhenUserHasPermission()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        var claims = new List<Claim>
        {
            new Claim("Permission", AuthorizationConstants.PatientManagementClaim)
        };
        var identity = new ClaimsIdentity(claims, "Test");
        httpContext.User = new ClaimsPrincipal(identity);
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _service.CanManagePatients();

        // Assert
        result.Should().BeTrue();
    }

    #endregion

    #region GetDataAccessFilterAsync Tests

    [Fact]
    public async Task GetDataAccessFilterAsync_ReturnsAll_WhenUserIsAdmin()
    {
        // Arrange
        var user = TestDataBuilder.CreateAspNetUser();
        var httpContext = new DefaultHttpContext();
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())
        };
        var identity = new ClaimsIdentity(claims, "Test");
        httpContext.User = new ClaimsPrincipal(identity);
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        _mockUserManager.Setup(x => x.FindByIdAsync(user.Id.ToString()))
            .ReturnsAsync(user);
        _mockUserManager.Setup(x => x.IsInRoleAsync(user, AuthorizationConstants.AdminRole))
            .ReturnsAsync(true);

        // Act
        var result = await _service.GetDataAccessFilterAsync();

        // Assert
        result.Should().Be("All");
    }

    [Fact]
    public async Task GetDataAccessFilterAsync_ReturnsDoctorFilter_WhenUserIsDoctor()
    {
        // Arrange
        var user = TestDataBuilder.CreateAspNetUser();
        var httpContext = new DefaultHttpContext();
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())
        };
        var identity = new ClaimsIdentity(claims, "Test");
        httpContext.User = new ClaimsPrincipal(identity);
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        _mockUserManager.Setup(x => x.FindByIdAsync(user.Id.ToString()))
            .ReturnsAsync(user);
        _mockUserManager.Setup(x => x.IsInRoleAsync(user, AuthorizationConstants.AdminRole))
            .ReturnsAsync(false);
        _mockUserManager.Setup(x => x.IsInRoleAsync(user, AuthorizationConstants.DoctorRole))
            .ReturnsAsync(true);

        // Act
        var result = await _service.GetDataAccessFilterAsync();

        // Assert
        result.Should().Contain("DoctorId");
        result.Should().Contain(user.Id.ToString());
    }

    #endregion
}

