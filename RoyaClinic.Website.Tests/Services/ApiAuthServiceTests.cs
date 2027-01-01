using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Moq;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Models.Api;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Services;

public class ApiAuthServiceTests
{
    private readonly Mock<UserManager<AspNetUser>> _mockUserManager;
    private readonly Mock<SignInManager<AspNetUser>> _mockSignInManager;
    private readonly Mock<IConfiguration> _mockConfiguration;
    private readonly ApiAuthService _service;

    public ApiAuthServiceTests()
    {
        var userStore = new Mock<IUserStore<AspNetUser>>();
        _mockUserManager = new Mock<UserManager<AspNetUser>>(
            userStore.Object, null!, null!, null!, null!, null!, null!, null!, null!);
        
        var contextAccessor = new Mock<Microsoft.AspNetCore.Http.IHttpContextAccessor>();
        var claimsFactory = new Mock<IUserClaimsPrincipalFactory<AspNetUser>>();
        var options = new Mock<Microsoft.Extensions.Options.IOptions<IdentityOptions>>();
        var logger = new Mock<Microsoft.Extensions.Logging.ILogger<SignInManager<AspNetUser>>>();
        var schemes = new Mock<Microsoft.AspNetCore.Authentication.IAuthenticationSchemeProvider>();
        var confirmation = new Mock<IUserConfirmation<AspNetUser>>();
        
        _mockSignInManager = new Mock<SignInManager<AspNetUser>>(
            _mockUserManager.Object,
            contextAccessor.Object,
            claimsFactory.Object,
            options.Object,
            logger.Object,
            schemes.Object,
            confirmation.Object);

        _mockConfiguration = new Mock<IConfiguration>();
        _mockConfiguration.Setup(c => c["Jwt:Key"]).Returns("YourSuperSecretKeyHere12345678901234567890");
        _mockConfiguration.Setup(c => c["Jwt:Issuer"]).Returns("RoyaClinic");
        _mockConfiguration.Setup(c => c["Jwt:Audience"]).Returns("RoyaClinicAPI");
        _mockConfiguration.Setup(c => c["Jwt:ExpiryInMinutes"]).Returns("60");

        _service = new ApiAuthService(_mockUserManager.Object, _mockSignInManager.Object, _mockConfiguration.Object);
    }

    #region LoginAsync Tests

    [Fact]
    public async Task LoginAsync_ReturnsSuccess_WhenCredentialsAreValid()
    {
        // Arrange
        var user = TestDataBuilder.CreateAspNetUser(u => u.Email = "test@test.com");
        var loginDto = new LoginDto { Email = "test@test.com", Password = "Password123!" };

        _mockUserManager.Setup(x => x.FindByEmailAsync(loginDto.Email))
            .ReturnsAsync(user);
        _mockSignInManager.Setup(x => x.CheckPasswordSignInAsync(user, loginDto.Password, false))
            .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Success);
        _mockUserManager.Setup(x => x.GetRolesAsync(user))
            .ReturnsAsync(new List<string> { "User" });

        // Act
        var result = await _service.LoginAsync(loginDto);

        // Assert
        result.Success.Should().BeTrue();
        result.Token.Should().NotBeNullOrEmpty();
        result.User.Should().NotBeNull();
    }

    [Fact]
    public async Task LoginAsync_ReturnsFailure_WhenUserNotFound()
    {
        // Arrange
        var loginDto = new LoginDto { Email = "nonexistent@test.com", Password = "Password123!" };

        _mockUserManager.Setup(x => x.FindByEmailAsync(loginDto.Email))
            .ReturnsAsync((AspNetUser?)null);

        // Act
        var result = await _service.LoginAsync(loginDto);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Contain("Invalid email or password");
    }

    [Fact]
    public async Task LoginAsync_ReturnsFailure_WhenPasswordIsIncorrect()
    {
        // Arrange
        var user = TestDataBuilder.CreateAspNetUser(u => u.Email = "test@test.com");
        var loginDto = new LoginDto { Email = "test@test.com", Password = "WrongPassword" };

        _mockUserManager.Setup(x => x.FindByEmailAsync(loginDto.Email))
            .ReturnsAsync(user);
        _mockSignInManager.Setup(x => x.CheckPasswordSignInAsync(user, loginDto.Password, false))
            .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Failed);

        // Act
        var result = await _service.LoginAsync(loginDto);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Contain("Invalid email or password");
    }

    #endregion

    #region ValidateUserToken Tests

    [Fact]
    public async Task ValidateUserToken_ReturnsTrue_WhenTokenIsValid()
    {
        // Arrange
        var user = TestDataBuilder.CreateAspNetUser();
        var loginDto = new LoginDto { Email = user.Email!, Password = "Password123!" };

        _mockUserManager.Setup(x => x.FindByEmailAsync(user.Email!))
            .ReturnsAsync(user);
        _mockSignInManager.Setup(x => x.CheckPasswordSignInAsync(user, loginDto.Password, false))
            .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Success);
        _mockUserManager.Setup(x => x.GetRolesAsync(user))
            .ReturnsAsync(new List<string>());

        var loginResult = await _service.LoginAsync(loginDto);
        loginResult.Success.Should().BeTrue();

        _mockUserManager.Setup(x => x.FindByIdAsync(user.Id.ToString()))
            .ReturnsAsync(user);

        // Act
        var result = await _service.ValidateUserToken(user.Id.ToString(), loginResult.Token!);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task ValidateUserToken_ReturnsFalse_WhenUserNotFound()
    {
        // Arrange
        _mockUserManager.Setup(x => x.FindByIdAsync("999"))
            .ReturnsAsync((AspNetUser?)null);

        // Act
        var result = await _service.ValidateUserToken("999", "invalid-token");

        // Assert
        result.Should().BeFalse();
    }

    #endregion
}

