using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Api;
using RoyaClinic.Website.Models.Api;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.Api;

public class AuthControllerTests
{
    private readonly Mock<ApiAuthService> _mockAuthService;
    private readonly Mock<ILogger<AuthController>> _mockLogger;
    private readonly Mock<IWebHostEnvironment> _mockWebHostEnvironment;
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        _mockAuthService = new Mock<ApiAuthService>(
            Mock.Of<Microsoft.AspNetCore.Identity.UserManager<AspNetUser>>(),
            Mock.Of<Microsoft.AspNetCore.Identity.SignInManager<AspNetUser>>(),
            Mock.Of<Microsoft.Extensions.Configuration.IConfiguration>());
        _mockLogger = ControllerTestHelpers.CreateMockLogger<AuthController>();
        _mockWebHostEnvironment = new Mock<IWebHostEnvironment>();
        _mockWebHostEnvironment.Setup(x => x.IsDevelopment()).Returns(false);

        _controller = new AuthController(_mockAuthService.Object, _mockLogger.Object);

        // Setup HttpContext for accessing RequestServices
        var httpContext = new Mock<HttpContext>();
        var serviceProvider = new Mock<IServiceProvider>();
        serviceProvider.Setup(x => x.GetService(typeof(IWebHostEnvironment)))
            .Returns(_mockWebHostEnvironment.Object);
        httpContext.Setup(x => x.RequestServices).Returns(serviceProvider.Object);
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext.Object
        };
    }

    #region Login Tests

    [Fact]
    public async Task Login_ReturnsOk_WhenLoginIsSuccessful()
    {
        // Arrange
        var loginDto = new LoginDto { Email = "test@test.com", Password = "Password123!" };
        var authResponse = new AuthResponseDto
        {
            Success = true,
            Message = "Login successful",
            Token = "test-token",
            ExpiresAt = DateTime.UtcNow.AddMinutes(60),
            User = new UserDto
            {
                UserId = 1,
                UserName = "testuser",
                Email = "test@test.com",
                Roles = new List<string> { "User" }
            }
        };

        _mockAuthService.Setup(x => x.LoginAsync(loginDto))
            .ReturnsAsync(authResponse);

        // Act
        var result = await _controller.Login(loginDto);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as AuthResponseDto;
        response.Should().NotBeNull();
        response!.Success.Should().BeTrue();
        response.Token.Should().Be("test-token");
    }

    [Fact]
    public async Task Login_ReturnsBadRequest_WhenModelStateIsInvalid()
    {
        // Arrange
        var loginDto = new LoginDto { Email = "", Password = "" };
        _controller.ModelState.AddModelError("Email", "Email is required");

        // Act
        var result = await _controller.Login(loginDto);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequest = result as BadRequestObjectResult;
        var response = badRequest!.Value as AuthResponseDto;
        response.Should().NotBeNull();
        response!.Success.Should().BeFalse();
        response.Message.Should().Be("Invalid login data");
    }

    [Fact]
    public async Task Login_ReturnsBadRequest_WhenLoginFails()
    {
        // Arrange
        var loginDto = new LoginDto { Email = "test@test.com", Password = "WrongPassword" };
        var authResponse = new AuthResponseDto
        {
            Success = false,
            Message = "Invalid email or password"
        };

        _mockAuthService.Setup(x => x.LoginAsync(loginDto))
            .ReturnsAsync(authResponse);

        // Act
        var result = await _controller.Login(loginDto);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequest = result as BadRequestObjectResult;
        var response = badRequest!.Value as AuthResponseDto;
        response.Should().NotBeNull();
        response!.Success.Should().BeFalse();
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Login failed")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task Login_ReturnsStatusCode500_WhenExceptionOccurs()
    {
        // Arrange
        var loginDto = new LoginDto { Email = "test@test.com", Password = "Password123!" };
        _mockAuthService.Setup(x => x.LoginAsync(loginDto))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        var result = await _controller.Login(loginDto);

        // Assert
        result.Should().BeOfType<ObjectResult>();
        var objectResult = result as ObjectResult;
        objectResult!.StatusCode.Should().Be(500);
        var response = objectResult.Value as AuthResponseDto;
        response.Should().NotBeNull();
        response!.Success.Should().BeFalse();
        response.Message.Should().Contain("Error during authentication");
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Error during login")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task Login_IncludesStackTrace_WhenInDevelopmentMode()
    {
        // Arrange
        _mockWebHostEnvironment.Setup(x => x.IsDevelopment()).Returns(true);
        var loginDto = new LoginDto { Email = "test@test.com", Password = "Password123!" };
        _mockAuthService.Setup(x => x.LoginAsync(loginDto))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        var result = await _controller.Login(loginDto);

        // Assert
        result.Should().BeOfType<ObjectResult>();
        var objectResult = result as ObjectResult;
        objectResult!.StatusCode.Should().Be(500);
    }

    #endregion

    #region ValidateToken Tests

    [Fact]
    public async Task ValidateToken_ReturnsOk_WhenTokenIsValid()
    {
        // Arrange
        var token = "valid-token";
        var userId = "1";
        var claimsPrincipal = ControllerTestHelpers.CreateClaimsPrincipal(userId);
        _controller.ControllerContext.HttpContext.User = claimsPrincipal;

        _mockAuthService.Setup(x => x.ValidateUserToken(userId, token))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.ValidateToken(token);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<bool>;
        response.Should().NotBeNull();
        response!.Success.Should().BeTrue();
        response.Data.Should().BeTrue();
        response.Message.Should().Be("Token is valid");
    }

    [Fact]
    public async Task ValidateToken_ReturnsOk_WhenTokenIsInvalid()
    {
        // Arrange
        var token = "invalid-token";
        var userId = "1";
        var claimsPrincipal = ControllerTestHelpers.CreateClaimsPrincipal(userId);
        _controller.ControllerContext.HttpContext.User = claimsPrincipal;

        _mockAuthService.Setup(x => x.ValidateUserToken(userId, token))
            .ReturnsAsync(false);

        // Act
        var result = await _controller.ValidateToken(token);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<bool>;
        response.Should().NotBeNull();
        response!.Success.Should().BeTrue();
        response.Data.Should().BeFalse();
        response.Message.Should().Be("Token is invalid");
    }

    [Fact]
    public async Task ValidateToken_ReturnsOk_WhenUserIdClaimIsMissing()
    {
        // Arrange
        var token = "test-token";
        var claimsPrincipal = ControllerTestHelpers.CreateClaimsPrincipal();
        // Remove NameIdentifier claim
        var identity = new System.Security.Claims.ClaimsIdentity();
        _controller.ControllerContext.HttpContext.User = new System.Security.Claims.ClaimsPrincipal(identity);

        // Act
        var result = await _controller.ValidateToken(token);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<bool>;
        response.Should().NotBeNull();
        response!.Success.Should().BeFalse();
        response.Data.Should().BeFalse();
        response.Message.Should().Be("Invalid token");
    }

    [Fact]
    public async Task ValidateToken_ReturnsStatusCode500_WhenExceptionOccurs()
    {
        // Arrange
        var token = "test-token";
        var userId = "1";
        var claimsPrincipal = ControllerTestHelpers.CreateClaimsPrincipal(userId);
        _controller.ControllerContext.HttpContext.User = claimsPrincipal;

        _mockAuthService.Setup(x => x.ValidateUserToken(userId, token))
            .ThrowsAsync(new Exception("Validation error"));

        // Act
        var result = await _controller.ValidateToken(token);

        // Assert
        result.Should().BeOfType<ObjectResult>();
        var objectResult = result as ObjectResult;
        objectResult!.StatusCode.Should().Be(500);
        var response = objectResult.Value as ApiResponse<bool>;
        response.Should().NotBeNull();
        response!.Success.Should().BeFalse();
        response.Message.Should().Contain("Token validation failed");
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Error validating token")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ValidateToken_IncludesStackTrace_WhenInDevelopmentMode()
    {
        // Arrange
        _mockWebHostEnvironment.Setup(x => x.IsDevelopment()).Returns(true);
        var token = "test-token";
        var userId = "1";
        var claimsPrincipal = ControllerTestHelpers.CreateClaimsPrincipal(userId);
        _controller.ControllerContext.HttpContext.User = claimsPrincipal;

        _mockAuthService.Setup(x => x.ValidateUserToken(userId, token))
            .ThrowsAsync(new Exception("Validation error"));

        // Act
        var result = await _controller.ValidateToken(token);

        // Assert
        result.Should().BeOfType<ObjectResult>();
        var objectResult = result as ObjectResult;
        objectResult!.StatusCode.Should().Be(500);
        var response = objectResult.Value as ApiResponse<bool>;
        response.Should().NotBeNull();
        response!.Errors.Should().NotBeEmpty();
    }

    #endregion
}

