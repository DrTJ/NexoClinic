using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class AccountControllerTests
{
    private readonly Mock<UserManager<AspNetUser>> _mockUserManager;
    private readonly Mock<SignInManager<AspNetUser>> _mockSignInManager;
    private readonly Mock<RoleManager<AspNetRole>> _mockRoleManager;
    private readonly Mock<ILogger<AccountController>> _mockLogger;
    private readonly Mock<IEmailService> _mockEmailService;
    private readonly AccountController _controller;

    public AccountControllerTests()
    {
        _mockUserManager = ControllerTestHelpers.CreateMockUserManager();
        _mockSignInManager = ControllerTestHelpers.CreateMockSignInManager(_mockUserManager);
        _mockRoleManager = CreateMockRoleManager();
        _mockLogger = ControllerTestHelpers.CreateMockLogger<AccountController>();
        _mockEmailService = new Mock<IEmailService>();

        _controller = new AccountController(
            _mockUserManager.Object,
            _mockSignInManager.Object,
            _mockRoleManager.Object,
            _mockLogger.Object,
            _mockEmailService.Object);

        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    #region Login Tests

    [Fact]
    public void Login_GET_ReturnsView_WithReturnUrl()
    {
        // Arrange
        var returnUrl = "/Home/Index";

        // Act
        var result = _controller.Login(returnUrl);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        viewResult!.ViewData["ReturnUrl"].Should().Be(returnUrl);
    }

    [Fact]
    public void Login_GET_ReturnsView_WithoutReturnUrl()
    {
        // Act
        var result = _controller.Login();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Login_POST_WithValidCredentials_ReturnsRedirectToLocal()
    {
        // Arrange
        var model = new LoginViewModel
        {
            Email = "test@test.com",
            Password = "Password123!",
            RememberMe = false
        };
        var returnUrl = "/Home/Index";

        ControllerTestHelpers.SetupSignInManagerPasswordSignInSuccess(_mockSignInManager);

        // Act
        var result = await _controller.Login(model, returnUrl);

        // Assert
        result.Should().BeOfType<RedirectResult>();
        var redirectResult = result as RedirectResult;
        redirectResult!.Url.Should().Be(returnUrl);

        _mockSignInManager.Verify(
            x => x.PasswordSignInAsync(
                model.Email,
                model.Password,
                model.RememberMe,
                false),
            Times.Once);

        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("User logged in")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task Login_POST_WithValidCredentials_NoReturnUrl_ReturnsRedirectToHome()
    {
        // Arrange
        var model = new LoginViewModel
        {
            Email = "test@test.com",
            Password = "Password123!",
            RememberMe = false
        };

        ControllerTestHelpers.SetupSignInManagerPasswordSignInSuccess(_mockSignInManager);

        // Act
        var result = await _controller.Login(model, null);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("Index");
        redirectResult.ControllerName.Should().Be("Home");
    }

    [Fact]
    public async Task Login_POST_WithInvalidCredentials_ReturnsViewWithModelError()
    {
        // Arrange
        var model = new LoginViewModel
        {
            Email = "test@test.com",
            Password = "WrongPassword",
            RememberMe = false
        };

        ControllerTestHelpers.SetupSignInManagerPasswordSignInFailure(_mockSignInManager);

        // Act
        var result = await _controller.Login(model, null);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        viewResult!.Model.Should().Be(model);
        _controller.ModelState.Should().ContainKey(string.Empty);
        _controller.ModelState[string.Empty]!.Errors.Should().Contain(e => e.ErrorMessage == "Invalid login attempt.");
    }

    [Fact]
    public async Task Login_POST_WithInvalidModel_ReturnsView()
    {
        // Arrange
        var model = new LoginViewModel
        {
            Email = "", // Invalid - required
            Password = "",
            RememberMe = false
        };
        _controller.ModelState.AddModelError("Email", "Email is required");

        // Act
        var result = await _controller.Login(model, null);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        viewResult!.Model.Should().Be(model);

        _mockSignInManager.Verify(
            x => x.PasswordSignInAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<bool>(),
                It.IsAny<bool>()),
            Times.Never);
    }

    #endregion

    #region Register Tests

    [Fact]
    public void Register_GET_ReturnsView()
    {
        // Act
        var result = _controller.Register();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Register_POST_WithValidModel_FirstUser_CreatesUserWithAdminRole()
    {
        // Arrange
        var model = new RegisterViewModel
        {
            FirstName = "John",
            LastName = "Doe",
            Email = "admin@test.com",
            UserName = "admin",
            Password = "Password123!",
            ConfirmPassword = "Password123!",
            PhoneNumber = "09123456789"
        };

        var user = TestDataBuilder.CreateAspNetUser(u => u.Email = model.Email);
        var adminRole = new AspNetRole { Name = AuthorizationConstants.AdminRole };

        // Setup empty Users collection (first user scenario)
        var emptyUsers = new List<AspNetUser>().AsQueryable();
        _mockUserManager.Setup(x => x.Users)
            .Returns(emptyUsers);

        ControllerTestHelpers.SetupUserManagerCreateSuccess(_mockUserManager);
        ControllerTestHelpers.SetupUserManagerAddClaims(_mockUserManager);

        _mockRoleManager.Setup(x => x.RoleExistsAsync(AuthorizationConstants.AdminRole))
            .ReturnsAsync(false);
        _mockRoleManager.Setup(x => x.CreateAsync(It.IsAny<AspNetRole>()))
            .ReturnsAsync(IdentityResult.Success);

        _mockUserManager.Setup(x => x.AddToRoleAsync(It.IsAny<AspNetUser>(), AuthorizationConstants.AdminRole))
            .ReturnsAsync(IdentityResult.Success);

        ControllerTestHelpers.SetupSignInManagerSignIn(_mockSignInManager);

        // Act
        var result = await _controller.Register(model);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("Index");
        redirectResult.ControllerName.Should().Be("Home");

        _mockUserManager.Verify(x => x.CreateAsync(
            It.Is<AspNetUser>(u => u.Email == model.Email && u.UserName == model.UserName),
            model.Password),
            Times.Once);

        _mockRoleManager.Verify(x => x.RoleExistsAsync(AuthorizationConstants.AdminRole), Times.Once);
        _mockRoleManager.Verify(x => x.CreateAsync(It.IsAny<AspNetRole>()), Times.Once);
        _mockUserManager.Verify(x => x.AddToRoleAsync(It.IsAny<AspNetUser>(), AuthorizationConstants.AdminRole), Times.Once);
        _mockUserManager.Verify(x => x.AddClaimsAsync(
            It.IsAny<AspNetUser>(),
            It.Is<IEnumerable<Claim>>(c => c.Any(cl => cl.Type == ClaimTypes.GivenName && cl.Value == model.FirstName) &&
                                           c.Any(cl => cl.Type == ClaimTypes.Surname && cl.Value == model.LastName))),
            Times.Once);
    }

    [Fact]
    public async Task Register_POST_WithValidModel_NotFirstUser_CreatesUserWithoutAdminRole()
    {
        // Arrange
        var model = new RegisterViewModel
        {
            FirstName = "Jane",
            LastName = "Smith",
            Email = "user@test.com",
            UserName = "user",
            Password = "Password123!",
            ConfirmPassword = "Password123!",
            PhoneNumber = "09123456789"
        };

        var existingUser = TestDataBuilder.CreateAspNetUser();
        var users = new List<AspNetUser> { existingUser }.AsQueryable();

        _mockUserManager.Setup(x => x.Users)
            .Returns(users);

        ControllerTestHelpers.SetupUserManagerCreateSuccess(_mockUserManager);
        ControllerTestHelpers.SetupUserManagerAddClaims(_mockUserManager);
        ControllerTestHelpers.SetupSignInManagerSignIn(_mockSignInManager);

        // Act
        var result = await _controller.Register(model);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("Index");
        redirectResult.ControllerName.Should().Be("Home");

        _mockUserManager.Verify(x => x.CreateAsync(It.IsAny<AspNetUser>(), model.Password), Times.Once);
        _mockRoleManager.Verify(x => x.RoleExistsAsync(It.IsAny<string>()), Times.Never);
        _mockUserManager.Verify(x => x.AddToRoleAsync(It.IsAny<AspNetUser>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Register_POST_WithValidModel_AdminRoleExists_DoesNotCreateRole()
    {
        // Arrange
        var model = new RegisterViewModel
        {
            FirstName = "Admin",
            LastName = "User",
            Email = "admin2@test.com",
            UserName = "admin2",
            Password = "Password123!",
            ConfirmPassword = "Password123!",
            PhoneNumber = "09123456789"
        };

        _mockUserManager.Setup(x => x.Users)
            .Returns(new List<AspNetUser>().AsQueryable());

        ControllerTestHelpers.SetupUserManagerCreateSuccess(_mockUserManager);
        ControllerTestHelpers.SetupUserManagerAddClaims(_mockUserManager);

        _mockRoleManager.Setup(x => x.RoleExistsAsync(AuthorizationConstants.AdminRole))
            .ReturnsAsync(true);

        _mockUserManager.Setup(x => x.AddToRoleAsync(It.IsAny<AspNetUser>(), AuthorizationConstants.AdminRole))
            .ReturnsAsync(IdentityResult.Success);

        ControllerTestHelpers.SetupSignInManagerSignIn(_mockSignInManager);

        // Act
        var result = await _controller.Register(model);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        _mockRoleManager.Verify(x => x.CreateAsync(It.IsAny<AspNetRole>()), Times.Never);
        _mockUserManager.Verify(x => x.AddToRoleAsync(It.IsAny<AspNetUser>(), AuthorizationConstants.AdminRole), Times.Once);
    }

    [Fact]
    public async Task Register_POST_WithInvalidModel_ReturnsView()
    {
        // Arrange
        var model = new RegisterViewModel
        {
            FirstName = "",
            LastName = "",
            Email = "invalid-email",
            UserName = "",
            Password = "123",
            ConfirmPassword = "456"
        };
        _controller.ModelState.AddModelError("Email", "Invalid email format");
        _controller.ModelState.AddModelError("Password", "Password too short");

        // Act
        var result = await _controller.Register(model);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        viewResult!.Model.Should().Be(model);

        _mockUserManager.Verify(x => x.CreateAsync(It.IsAny<AspNetUser>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Register_POST_UserCreationFails_ReturnsViewWithErrors()
    {
        // Arrange
        var model = new RegisterViewModel
        {
            FirstName = "John",
            LastName = "Doe",
            Email = "test@test.com",
            UserName = "testuser",
            Password = "Password123!",
            ConfirmPassword = "Password123!",
            PhoneNumber = "09123456789"
        };

        var errors = new[]
        {
            new IdentityError { Code = "DuplicateUserName", Description = "Username already exists" }
        };

        _mockUserManager.Setup(x => x.Users)
            .Returns(new List<AspNetUser>().AsQueryable());

        ControllerTestHelpers.SetupUserManagerCreateFailure(_mockUserManager, errors);

        // Act
        var result = await _controller.Register(model);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        viewResult!.Model.Should().Be(model);
        _controller.ModelState.Should().ContainKey(string.Empty);
        _controller.ModelState[string.Empty]!.Errors.Should().Contain(e => e.ErrorMessage == "Username already exists");
    }

    #endregion

    #region Logout Tests

    [Fact]
    public async Task Logout_POST_SignsOutAndRedirects()
    {
        // Arrange
        ControllerTestHelpers.SetupSignInManagerSignOut(_mockSignInManager);

        // Act
        var result = await _controller.Logout();

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("Index");
        redirectResult.ControllerName.Should().Be("Home");

        _mockSignInManager.Verify(x => x.SignOutAsync(), Times.Once);
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("User logged out")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    #endregion

    #region AccessDenied Tests

    [Fact]
    public void AccessDenied_GET_ReturnsView()
    {
        // Act
        var result = _controller.AccessDenied();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region ForgotPassword Tests

    [Fact]
    public void ForgotPassword_GET_ReturnsView()
    {
        // Act
        var result = _controller.ForgotPassword();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task ForgotPassword_POST_WithValidEmail_ConfirmedUser_SendsEmailAndRedirects()
    {
        // Arrange
        var model = new ForgotPasswordViewModel
        {
            Email = "test@test.com"
        };

        var user = TestDataBuilder.CreateAspNetUser(u => u.Email = model.Email);
        var token = "reset-token";

        ControllerTestHelpers.SetupUserManagerFindByEmail(_mockUserManager, user);
        ControllerTestHelpers.SetupUserManagerIsEmailConfirmed(_mockUserManager, true);
        ControllerTestHelpers.SetupUserManagerGeneratePasswordResetToken(_mockUserManager, token);
        _mockEmailService.Setup(x => x.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.ForgotPassword(model);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be(nameof(AccountController.ForgotPasswordConfirmation));

        _mockUserManager.Verify(x => x.FindByEmailAsync(model.Email), Times.Once);
        _mockUserManager.Verify(x => x.IsEmailConfirmedAsync(user), Times.Once);
        _mockUserManager.Verify(x => x.GeneratePasswordResetTokenAsync(user), Times.Once);
        _mockEmailService.Verify(x => x.SendEmailAsync(
            model.Email,
            It.Is<string>(s => s.Contains("بازنشانی رمز عبور")),
            It.Is<string>(b => b.Contains("بازنشانی رمز عبور"))),
            Times.Once);
    }

    [Fact]
    public async Task ForgotPassword_POST_WithValidEmail_UnconfirmedUser_RedirectsWithoutSendingEmail()
    {
        // Arrange
        var model = new ForgotPasswordViewModel
        {
            Email = "test@test.com"
        };

        var user = TestDataBuilder.CreateAspNetUser(u => u.Email = model.Email);

        ControllerTestHelpers.SetupUserManagerFindByEmail(_mockUserManager, user);
        ControllerTestHelpers.SetupUserManagerIsEmailConfirmed(_mockUserManager, false);

        // Act
        var result = await _controller.ForgotPassword(model);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be(nameof(AccountController.ForgotPasswordConfirmation));

        _mockUserManager.Verify(x => x.GeneratePasswordResetTokenAsync(It.IsAny<AspNetUser>()), Times.Never);
        _mockEmailService.Verify(x => x.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ForgotPassword_POST_WithNonExistentEmail_RedirectsWithoutSendingEmail()
    {
        // Arrange
        var model = new ForgotPasswordViewModel
        {
            Email = "nonexistent@test.com"
        };

        _mockUserManager.Setup(x => x.FindByEmailAsync(It.IsAny<string>()))
            .ReturnsAsync((AspNetUser?)null);

        // Act
        var result = await _controller.ForgotPassword(model);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be(nameof(AccountController.ForgotPasswordConfirmation));

        _mockUserManager.Verify(x => x.GeneratePasswordResetTokenAsync(It.IsAny<AspNetUser>()), Times.Never);
        _mockEmailService.Verify(x => x.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ForgotPassword_POST_WithInvalidModel_ReturnsView()
    {
        // Arrange
        var model = new ForgotPasswordViewModel
        {
            Email = "invalid-email"
        };
        _controller.ModelState.AddModelError("Email", "Invalid email format");

        // Act
        var result = await _controller.ForgotPassword(model);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        viewResult!.Model.Should().Be(model);

        _mockUserManager.Verify(x => x.FindByEmailAsync(It.IsAny<string>()), Times.Never);
    }

    #endregion

    #region ForgotPasswordConfirmation Tests

    [Fact]
    public void ForgotPasswordConfirmation_GET_ReturnsView()
    {
        // Act
        var result = _controller.ForgotPasswordConfirmation();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region ResetPassword Tests

    [Fact]
    public void ResetPassword_GET_WithValidCode_ReturnsViewWithModel()
    {
        // Arrange
        var code = "encoded-token";
        var email = "test@test.com";
        var decodedCode = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes("decoded-token"));

        // Act
        var result = _controller.ResetPassword(decodedCode, email);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as ResetPasswordViewModel;
        model.Should().NotBeNull();
        model!.Email.Should().Be(email);
        model.Code.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void ResetPassword_GET_WithNullCode_ReturnsBadRequest()
    {
        // Act
        var result = _controller.ResetPassword(null, "test@test.com");

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequest = result as BadRequestObjectResult;
        badRequest!.Value.Should().Be("کد بازنشانی رمز عبور الزامی است.");
    }

    [Fact]
    public void ResetPassword_GET_WithNullEmail_ReturnsViewWithEmptyEmail()
    {
        // Arrange
        var decodedCode = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes("decoded-token"));

        // Act
        var result = _controller.ResetPassword(decodedCode, null);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as ResetPasswordViewModel;
        model.Should().NotBeNull();
        model!.Email.Should().BeEmpty();
    }

    [Fact]
    public async Task ResetPassword_POST_WithValidModel_ResetsPasswordAndRedirects()
    {
        // Arrange
        var model = new ResetPasswordViewModel
        {
            Email = "test@test.com",
            Code = "reset-token",
            NewPassword = "NewPassword123!",
            ConfirmPassword = "NewPassword123!"
        };

        var user = TestDataBuilder.CreateAspNetUser(u => u.Email = model.Email);

        ControllerTestHelpers.SetupUserManagerFindByEmail(_mockUserManager, user);
        ControllerTestHelpers.SetupUserManagerResetPasswordSuccess(_mockUserManager);

        // Act
        var result = await _controller.ResetPassword(model);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be(nameof(AccountController.ResetPasswordConfirmation));

        _mockUserManager.Verify(x => x.FindByEmailAsync(model.Email), Times.Once);
        _mockUserManager.Verify(x => x.ResetPasswordAsync(user, model.Code, model.NewPassword), Times.Once);
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Password reset successful")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task ResetPassword_POST_WithNonExistentUser_RedirectsToConfirmation()
    {
        // Arrange
        var model = new ResetPasswordViewModel
        {
            Email = "nonexistent@test.com",
            Code = "reset-token",
            NewPassword = "NewPassword123!",
            ConfirmPassword = "NewPassword123!"
        };

        _mockUserManager.Setup(x => x.FindByEmailAsync(It.IsAny<string>()))
            .ReturnsAsync((AspNetUser?)null);

        // Act
        var result = await _controller.ResetPassword(model);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be(nameof(AccountController.ResetPasswordConfirmation));

        _mockUserManager.Verify(x => x.ResetPasswordAsync(It.IsAny<AspNetUser>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ResetPassword_POST_WithInvalidToken_ReturnsViewWithErrors()
    {
        // Arrange
        var model = new ResetPasswordViewModel
        {
            Email = "test@test.com",
            Code = "invalid-token",
            NewPassword = "NewPassword123!",
            ConfirmPassword = "NewPassword123!"
        };

        var user = TestDataBuilder.CreateAspNetUser(u => u.Email = model.Email);
        var errors = new[]
        {
            new IdentityError { Code = "InvalidToken", Description = "Invalid token" }
        };

        ControllerTestHelpers.SetupUserManagerFindByEmail(_mockUserManager, user);
        ControllerTestHelpers.SetupUserManagerResetPasswordFailure(_mockUserManager, errors);

        // Act
        var result = await _controller.ResetPassword(model);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        viewResult!.Model.Should().Be(model);
        _controller.ModelState.Should().ContainKey(string.Empty);
        _controller.ModelState[string.Empty]!.Errors.Should().Contain(e => e.ErrorMessage == "Invalid token");
    }

    [Fact]
    public async Task ResetPassword_POST_WithInvalidModel_ReturnsView()
    {
        // Arrange
        var model = new ResetPasswordViewModel
        {
            Email = "invalid-email",
            Code = "reset-token",
            NewPassword = "123",
            ConfirmPassword = "456"
        };
        _controller.ModelState.AddModelError("Email", "Invalid email format");
        _controller.ModelState.AddModelError("NewPassword", "Password too short");

        // Act
        var result = await _controller.ResetPassword(model);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        viewResult!.Model.Should().Be(model);

        _mockUserManager.Verify(x => x.FindByEmailAsync(It.IsAny<string>()), Times.Never);
    }

    #endregion

    #region ResetPasswordConfirmation Tests

    [Fact]
    public void ResetPasswordConfirmation_GET_ReturnsView()
    {
        // Act
        var result = _controller.ResetPasswordConfirmation();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Helper Methods

    private static Mock<RoleManager<AspNetRole>> CreateMockRoleManager()
    {
        var store = new Mock<IRoleStore<AspNetRole>>();
        return new Mock<RoleManager<AspNetRole>>(
            store.Object,
            null!, // roleValidators
            null!, // keyNormalizer
            null!, // errors
            null!  // logger
        );
    }

    #endregion
}

