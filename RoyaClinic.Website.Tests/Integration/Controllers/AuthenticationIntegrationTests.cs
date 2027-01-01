using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using System.Security.Claims;
using System.Text;
using Xunit;

namespace RoyaClinic.Website.Tests.Integration.Controllers;

/// <summary>
/// Integration tests for authentication flows (login, registration, password reset)
/// Tests end-to-end authentication scenarios using in-memory database
/// </summary>
public class AuthenticationIntegrationTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly UserManager<AspNetUser> _userManager;
    private readonly SignInManager<AspNetUser> _signInManager;
    private readonly RoleManager<AspNetRole> _roleManager;
    private readonly AccountController _controller;
    private readonly Mock<IEmailService> _mockEmailService;

    public AuthenticationIntegrationTests()
    {
        // Create in-memory database
        _context = DbContextFactory.CreateInMemoryContext();

        // Setup Identity services with in-memory stores
        var userStore = new Microsoft.AspNetCore.Identity.EntityFrameworkCore.UserStore<AspNetUser, AspNetRole, ClinicDataContext, long>(
            _context);
        var roleStore = new Microsoft.AspNetCore.Identity.EntityFrameworkCore.RoleStore<AspNetRole, ClinicDataContext, long>(
            _context);

        var identityOptions = Microsoft.Extensions.Options.Options.Create(new IdentityOptions());
        var passwordHasher = new PasswordHasher<AspNetUser>();
        var userValidators = new List<IUserValidator<AspNetUser>>();
        var passwordValidators = new List<IPasswordValidator<AspNetUser>>();
        var keyNormalizer = new Microsoft.AspNetCore.Identity.LookupNormalizer();
        var errors = new IdentityErrorDescriber();
        var services = new Mock<IServiceProvider>();
        var logger = new Mock<ILogger<UserManager<AspNetUser>>>();

        _userManager = new UserManager<AspNetUser>(
            userStore,
            identityOptions,
            passwordHasher,
            userValidators,
            passwordValidators,
            keyNormalizer,
            errors,
            services.Object,
            logger.Object);

        var roleValidators = new List<IRoleValidator<AspNetRole>>();
        var roleLogger = new Mock<ILogger<RoleManager<AspNetRole>>>();
        var roleOptions = Microsoft.Extensions.Options.Options.Create(new IdentityOptions());
        _roleManager = new RoleManager<AspNetRole>(
            roleStore,
            roleValidators,
            keyNormalizer,
            errors,
            roleLogger.Object);

        var httpContextAccessor = new Mock<Microsoft.AspNetCore.Http.IHttpContextAccessor>();
        var userClaimsPrincipalFactory = new Microsoft.AspNetCore.Identity.UserClaimsPrincipalFactory<AspNetUser, AspNetRole>(
            _userManager,
            _roleManager,
            identityOptions);
        var optionsAccessor = identityOptions;
        var signInLogger = new Mock<ILogger<SignInManager<AspNetUser>>>();
        var schemes = new Mock<Microsoft.AspNetCore.Authentication.IAuthenticationSchemeProvider>();
        var confirmation = new Mock<IUserConfirmation<AspNetUser>>();

        _signInManager = new SignInManager<AspNetUser>(
            _userManager,
            httpContextAccessor.Object,
            userClaimsPrincipalFactory,
            optionsAccessor,
            signInLogger.Object,
            schemes.Object,
            confirmation.Object);

        _mockEmailService = new Mock<IEmailService>();
        _mockEmailService.Setup(x => x.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(true);

        var controllerLogger = new Mock<ILogger<AccountController>>();
        _controller = new AccountController(
            _userManager,
            _signInManager,
            _roleManager,
            controllerLogger.Object,
            _mockEmailService.Object);

        // Setup controller context
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    [Fact]
    public async Task Register_NewUser_Success()
    {
        // Arrange
        var model = new RegisterViewModel
        {
            UserName = "testuser",
            Email = "test@example.com",
            Password = "Test@12345",
            ConfirmPassword = "Test@12345",
            FirstName = "Test",
            LastName = "User",
            PhoneNumber = "09123456789"
        };

        // Act
        var result = await _controller.Register(model);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("Index");
        redirectResult.ControllerName.Should().Be("Home");

        // Verify user was created
        var user = await _userManager.FindByEmailAsync(model.Email);
        user.Should().NotBeNull();
        user!.Email.Should().Be(model.Email);
        user.UserName.Should().Be(model.UserName);

        // Verify claims were added
        var claims = await _userManager.GetClaimsAsync(user);
        claims.Should().Contain(c => c.Type == ClaimTypes.GivenName && c.Value == model.FirstName);
        claims.Should().Contain(c => c.Type == ClaimTypes.Surname && c.Value == model.LastName);
    }

    [Fact]
    public async Task Register_FirstUser_GetsAdminRole()
    {
        // Arrange
        var model = new RegisterViewModel
        {
            UserName = "adminuser",
            Email = "admin@example.com",
            Password = "Admin@12345",
            ConfirmPassword = "Admin@12345",
            FirstName = "Admin",
            LastName = "User",
            PhoneNumber = "09123456789"
        };

        // Act
        var result = await _controller.Register(model);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();

        // Verify user was created
        var user = await _userManager.FindByEmailAsync(model.Email);
        user.Should().NotBeNull();

        // Verify admin role exists
        var adminRoleExists = await _roleManager.RoleExistsAsync(AuthorizationConstants.AdminRole);
        adminRoleExists.Should().BeTrue();

        // Verify user has admin role
        var isInRole = await _userManager.IsInRoleAsync(user!, AuthorizationConstants.AdminRole);
        isInRole.Should().BeTrue();
    }

    [Fact]
    public async Task Register_InvalidModel_ReturnsView()
    {
        // Arrange
        var model = new RegisterViewModel
        {
            UserName = "",
            Email = "invalid-email",
            Password = "short",
            ConfirmPassword = "different"
        };
        _controller.ModelState.AddModelError("Email", "Invalid email");

        // Act
        var result = await _controller.Register(model);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        viewResult!.Model.Should().Be(model);
    }

    [Fact]
    public async Task Login_ValidCredentials_Success()
    {
        // Arrange: Create a user
        var user = TestDataBuilder.CreateAspNetUser(u =>
        {
            u.Email = "test@example.com";
            u.UserName = "testuser";
            u.EmailConfirmed = true;
        });
        await _userManager.CreateAsync(user, "Test@12345");

        var model = new LoginViewModel
        {
            Email = "test@example.com",
            Password = "Test@12345",
            RememberMe = false
        };

        // Act
        var result = await _controller.Login(model);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("Index");
        redirectResult.ControllerName.Should().Be("Home");
    }

    [Fact]
    public async Task Login_InvalidCredentials_ReturnsViewWithError()
    {
        // Arrange: Create a user
        var user = TestDataBuilder.CreateAspNetUser(u =>
        {
            u.Email = "test@example.com";
            u.UserName = "testuser";
            u.EmailConfirmed = true;
        });
        await _userManager.CreateAsync(user, "Test@12345");

        var model = new LoginViewModel
        {
            Email = "test@example.com",
            Password = "WrongPassword",
            RememberMe = false
        };

        // Act
        var result = await _controller.Login(model);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        viewResult!.Model.Should().Be(model);
        _controller.ModelState.Should().ContainKey(string.Empty);
    }

    [Fact]
    public async Task Login_WithReturnUrl_RedirectsToReturnUrl()
    {
        // Arrange: Create a user
        var user = TestDataBuilder.CreateAspNetUser(u =>
        {
            u.Email = "test@example.com";
            u.UserName = "testuser";
            u.EmailConfirmed = true;
        });
        await _userManager.CreateAsync(user, "Test@12345");

        var model = new LoginViewModel
        {
            Email = "test@example.com",
            Password = "Test@12345",
            RememberMe = false
        };

        // Act
        var result = await _controller.Login(model, "/Appointment/Index");

        // Assert
        result.Should().BeOfType<RedirectResult>();
        var redirectResult = result as RedirectResult;
        redirectResult!.Url.Should().Be("/Appointment/Index");
    }

    [Fact]
    public async Task Logout_Success()
    {
        // Arrange: Create and sign in a user
        var user = TestDataBuilder.CreateAspNetUser(u =>
        {
            u.Email = "test@example.com";
            u.UserName = "testuser";
        });
        await _userManager.CreateAsync(user, "Test@12345");
        await _signInManager.SignInAsync(user, isPersistent: false);

        // Act
        var result = await _controller.Logout();

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("Index");
        redirectResult.ControllerName.Should().Be("Home");
    }

    [Fact]
    public async Task ForgotPassword_ValidEmail_SendsEmail()
    {
        // Arrange: Create a user with confirmed email
        var user = TestDataBuilder.CreateAspNetUser(u =>
        {
            u.Email = "test@example.com";
            u.UserName = "testuser";
            u.EmailConfirmed = true;
        });
        await _userManager.CreateAsync(user, "Test@12345");

        var model = new ForgotPasswordViewModel
        {
            Email = "test@example.com"
        };

        // Act
        var result = await _controller.ForgotPassword(model);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("ForgotPasswordConfirmation");

        // Verify email was sent
        _mockEmailService.Verify(
            x => x.SendEmailAsync(
                It.Is<string>(e => e == "test@example.com"),
                It.Is<string>(s => s.Contains("بازنشانی رمز عبور")),
                It.IsAny<string>()),
            Times.Once);
    }

    [Fact]
    public async Task ForgotPassword_NonExistentEmail_StillShowsConfirmation()
    {
        // Arrange: Don't create any user
        var model = new ForgotPasswordViewModel
        {
            Email = "nonexistent@example.com"
        };

        // Act
        var result = await _controller.ForgotPassword(model);

        // Assert: Should still redirect to confirmation (security: don't reveal user existence)
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("ForgotPasswordConfirmation");

        // Email should not be sent
        _mockEmailService.Verify(
            x => x.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task ForgotPassword_UnconfirmedEmail_StillShowsConfirmation()
    {
        // Arrange: Create a user with unconfirmed email
        var user = TestDataBuilder.CreateAspNetUser(u =>
        {
            u.Email = "test@example.com";
            u.UserName = "testuser";
            u.EmailConfirmed = false; // Not confirmed
        });
        await _userManager.CreateAsync(user, "Test@12345");

        var model = new ForgotPasswordViewModel
        {
            Email = "test@example.com"
        };

        // Act
        var result = await _controller.ForgotPassword(model);

        // Assert: Should still redirect to confirmation (security: don't reveal email confirmation status)
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("ForgotPasswordConfirmation");

        // Email should not be sent
        _mockEmailService.Verify(
            x => x.SendEmailAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task ResetPassword_ValidToken_Success()
    {
        // Arrange: Create a user
        var user = TestDataBuilder.CreateAspNetUser(u =>
        {
            u.Email = "test@example.com";
            u.UserName = "testuser";
            u.EmailConfirmed = true;
        });
        await _userManager.CreateAsync(user, "OldPassword@12345");

        // Generate reset token
        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

        var model = new ResetPasswordViewModel
        {
            Email = "test@example.com",
            Code = token, // Use decoded token
            NewPassword = "NewPassword@12345",
            ConfirmPassword = "NewPassword@12345"
        };

        // Act
        var result = await _controller.ResetPassword(model);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("ResetPasswordConfirmation");

        // Verify password was changed
        var signInResult = await _signInManager.CheckPasswordSignInAsync(user, "NewPassword@12345", false);
        signInResult.Succeeded.Should().BeTrue();
    }

    [Fact]
    public async Task ResetPassword_InvalidToken_Fails()
    {
        // Arrange: Create a user
        var user = TestDataBuilder.CreateAspNetUser(u =>
        {
            u.Email = "test@example.com";
            u.UserName = "testuser";
            u.EmailConfirmed = true;
        });
        await _userManager.CreateAsync(user, "OldPassword@12345");

        var model = new ResetPasswordViewModel
        {
            Email = "test@example.com",
            Code = "invalid-token",
            NewPassword = "NewPassword@12345",
            ConfirmPassword = "NewPassword@12345"
        };

        // Act
        var result = await _controller.ResetPassword(model);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        viewResult!.Model.Should().Be(model);
        _controller.ModelState.Should().ContainKey(string.Empty);

        // Verify password was NOT changed
        var signInResult = await _signInManager.CheckPasswordSignInAsync(user, "NewPassword@12345", false);
        signInResult.Succeeded.Should().BeFalse();
    }

    [Fact]
    public async Task ResetPassword_NonExistentUser_StillShowsConfirmation()
    {
        // Arrange: Don't create any user
        var model = new ResetPasswordViewModel
        {
            Email = "nonexistent@example.com",
            Code = "some-token",
            NewPassword = "NewPassword@12345",
            ConfirmPassword = "NewPassword@12345"
        };

        // Act
        var result = await _controller.ResetPassword(model);

        // Assert: Should still redirect to confirmation (security: don't reveal user existence)
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("ResetPasswordConfirmation");
    }

    [Fact]
    public async Task CompletePasswordResetFlow_EndToEnd_Success()
    {
        // Arrange: Create a user
        var user = TestDataBuilder.CreateAspNetUser(u =>
        {
            u.Email = "test@example.com";
            u.UserName = "testuser";
            u.EmailConfirmed = true;
        });
        await _userManager.CreateAsync(user, "OldPassword@12345");

        // Step 1: Request password reset
        var forgotPasswordModel = new ForgotPasswordViewModel
        {
            Email = "test@example.com"
        };
        var forgotPasswordResult = await _controller.ForgotPassword(forgotPasswordModel);
        forgotPasswordResult.Should().BeOfType<RedirectToActionResult>();

        // Step 2: Get reset token (simulating what would be in the email)
        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

        // Step 3: Reset password
        var resetPasswordModel = new ResetPasswordViewModel
        {
            Email = "test@example.com",
            Code = token,
            NewPassword = "NewPassword@12345",
            ConfirmPassword = "NewPassword@12345"
        };
        var resetPasswordResult = await _controller.ResetPassword(resetPasswordModel);
        resetPasswordResult.Should().BeOfType<RedirectToActionResult>();

        // Step 4: Verify new password works
        var signInResult = await _signInManager.CheckPasswordSignInAsync(user, "NewPassword@12345", false);
        signInResult.Succeeded.Should().BeTrue();

        // Step 5: Verify old password doesn't work
        var oldPasswordResult = await _signInManager.CheckPasswordSignInAsync(user, "OldPassword@12345", false);
        oldPasswordResult.Succeeded.Should().BeFalse();
    }

    public void Dispose()
    {
        _context?.Dispose();
        _userManager?.Dispose();
        _signInManager?.Dispose();
        _roleManager?.Dispose();
    }
}

