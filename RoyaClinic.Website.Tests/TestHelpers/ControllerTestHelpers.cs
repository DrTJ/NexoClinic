using System.Linq;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using Moq;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Tests.TestHelpers;

/// <summary>
/// Helper methods for setting up controller tests with mocked dependencies
/// </summary>
public static class ControllerTestHelpers
{
    /// <summary>
    /// Creates a mock UserManager for testing
    /// </summary>
    public static Mock<UserManager<AspNetUser>> CreateMockUserManager()
    {
        var store = new Mock<IUserStore<AspNetUser>>();
        return new Mock<UserManager<AspNetUser>>(
            store.Object,
            null!, // options
            null!, // passwordHasher
            null!, // userValidators
            null!, // passwordValidators
            null!, // keyNormalizer
            null!, // errors
            null!, // services
            null!  // logger
        );
    }

    /// <summary>
    /// Creates a mock SignInManager for testing
    /// </summary>
    public static Mock<SignInManager<AspNetUser>> CreateMockSignInManager(
        Mock<UserManager<AspNetUser>>? userManager = null)
    {
        userManager ??= CreateMockUserManager();

        var contextAccessor = new Mock<IHttpContextAccessor>();
        var claimsFactory = new Mock<IUserClaimsPrincipalFactory<AspNetUser>>();
        var optionsAccessor = new Mock<Microsoft.Extensions.Options.IOptions<IdentityOptions>>();
        var logger = new Mock<Microsoft.Extensions.Logging.ILogger<SignInManager<AspNetUser>>>();
        var schemes = new Mock<Microsoft.AspNetCore.Authentication.IAuthenticationSchemeProvider>();

        return new Mock<SignInManager<AspNetUser>>(
            userManager.Object,
            contextAccessor.Object,
            claimsFactory.Object,
            optionsAccessor.Object,
            logger.Object,
            schemes.Object,
            null! // confirmation
        );
    }

    /// <summary>
    /// Creates a ClaimsPrincipal with specified claims for testing authenticated users
    /// </summary>
    public static ClaimsPrincipal CreateClaimsPrincipal(
        string userId = "1",
        string userName = "testuser",
        string email = "test@test.com",
        params Claim[] additionalClaims)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Name, userName),
            new Claim(ClaimTypes.Email, email)
        };

        claims.AddRange(additionalClaims);

        var identity = new ClaimsIdentity(claims, "TestAuth");
        return new ClaimsPrincipal(identity);
    }

    /// <summary>
    /// Sets up a controller with a mock HttpContext, User, and TempData
    /// </summary>
    public static void SetupControllerContext(
        Controller controller,
        ClaimsPrincipal? user = null,
        string? scheme = "https",
        string? host = "localhost")
    {
        user ??= CreateClaimsPrincipal();

        var httpContext = new Mock<HttpContext>();
        httpContext.Setup(c => c.User).Returns(user);
        httpContext.Setup(c => c.Request.Scheme).Returns(scheme ?? "https");
        httpContext.Setup(c => c.Request.Host).Returns(new HostString(host ?? "localhost"));
        httpContext.Setup(c => c.Request.PathBase).Returns(PathString.Empty);

        var actionContext = new ActionContext(
            httpContext.Object,
            new RouteData(),
            new ControllerActionDescriptor
            {
                ControllerName = controller.GetType().Name.Replace("Controller", ""),
                ActionName = "Test"
            });

        controller.ControllerContext = new ControllerContext(actionContext);

        // Setup TempData
        var tempDataProvider = new Mock<ITempDataProvider>();
        controller.TempData = new TempDataDictionary(
            httpContext.Object,
            tempDataProvider.Object);

        // Setup Url helper
        var urlHelper = new Mock<IUrlHelper>();
        urlHelper.Setup(x => x.Action(It.IsAny<UrlActionContext>()))
            .Returns((UrlActionContext context) => 
            {
                var url = $"/{context.Controller}/{context.Action}";
                if (context.Values != null && context.Values.Count > 0)
                {
                    var queryString = string.Join("&", context.Values.Select(kvp => $"{kvp.Key}={kvp.Value}"));
                    url += $"?{queryString}";
                }
                return url;
            });
        urlHelper.Setup(x => x.IsLocalUrl(It.IsAny<string>()))
            .Returns((string url) => !string.IsNullOrEmpty(url) && (url.StartsWith("/") || url.StartsWith("~/")));
        controller.Url = urlHelper.Object;
    }

    /// <summary>
    /// Creates a mock ILogger for testing
    /// </summary>
    public static Mock<ILogger<T>> CreateMockLogger<T>()
    {
        return new Mock<ILogger<T>>();
    }

    /// <summary>
    /// Sets up UserManager mock to return a user when FindByEmailAsync is called
    /// </summary>
    public static void SetupUserManagerFindByEmail(
        Mock<UserManager<AspNetUser>> userManager,
        AspNetUser user)
    {
        userManager.Setup(x => x.FindByEmailAsync(It.IsAny<string>()))
            .ReturnsAsync((string email) => 
                user.Email == email ? user : null);
    }

    /// <summary>
    /// Sets up UserManager mock to return a user when FindByIdAsync is called
    /// </summary>
    public static void SetupUserManagerFindById(
        Mock<UserManager<AspNetUser>> userManager,
        AspNetUser user)
    {
        userManager.Setup(x => x.FindByIdAsync(It.IsAny<string>()))
            .ReturnsAsync((string id) => 
                user.Id.ToString() == id ? user : null);
    }

    /// <summary>
    /// Sets up UserManager mock for successful user creation
    /// </summary>
    public static void SetupUserManagerCreateSuccess(
        Mock<UserManager<AspNetUser>> userManager)
    {
        userManager.Setup(x => x.CreateAsync(It.IsAny<AspNetUser>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Success);
    }

    /// <summary>
    /// Sets up UserManager mock for failed user creation
    /// </summary>
    public static void SetupUserManagerCreateFailure(
        Mock<UserManager<AspNetUser>> userManager,
        params IdentityError[] errors)
    {
        userManager.Setup(x => x.CreateAsync(It.IsAny<AspNetUser>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Failed(errors));
    }

    /// <summary>
    /// Sets up SignInManager mock for successful password sign in
    /// </summary>
    public static void SetupSignInManagerPasswordSignInSuccess(
        Mock<SignInManager<AspNetUser>> signInManager)
    {
        signInManager.Setup(x => x.PasswordSignInAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<bool>(),
                It.IsAny<bool>()))
            .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Success);
    }

    /// <summary>
    /// Sets up SignInManager mock for failed password sign in
    /// </summary>
    public static void SetupSignInManagerPasswordSignInFailure(
        Mock<SignInManager<AspNetUser>> signInManager)
    {
        signInManager.Setup(x => x.PasswordSignInAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<bool>(),
                It.IsAny<bool>()))
            .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Failed);
    }

    /// <summary>
    /// Sets up UserManager mock for password reset token generation
    /// </summary>
    public static void SetupUserManagerGeneratePasswordResetToken(
        Mock<UserManager<AspNetUser>> userManager,
        string token = "test-token")
    {
        userManager.Setup(x => x.GeneratePasswordResetTokenAsync(It.IsAny<AspNetUser>()))
            .ReturnsAsync(token);
    }

    /// <summary>
    /// Sets up UserManager mock for successful password reset
    /// </summary>
    public static void SetupUserManagerResetPasswordSuccess(
        Mock<UserManager<AspNetUser>> userManager)
    {
        userManager.Setup(x => x.ResetPasswordAsync(
                It.IsAny<AspNetUser>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Success);
    }

    /// <summary>
    /// Sets up UserManager mock for failed password reset
    /// </summary>
    public static void SetupUserManagerResetPasswordFailure(
        Mock<UserManager<AspNetUser>> userManager,
        params IdentityError[] errors)
    {
        userManager.Setup(x => x.ResetPasswordAsync(
                It.IsAny<AspNetUser>(),
                It.IsAny<string>(),
                It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Failed(errors));
    }

    /// <summary>
    /// Sets up UserManager mock to check if email is confirmed
    /// </summary>
    public static void SetupUserManagerIsEmailConfirmed(
        Mock<UserManager<AspNetUser>> userManager,
        bool isConfirmed = true)
    {
        userManager.Setup(x => x.IsEmailConfirmedAsync(It.IsAny<AspNetUser>()))
            .ReturnsAsync(isConfirmed);
    }

    /// <summary>
    /// Sets up UserManager mock for adding claims
    /// </summary>
    public static void SetupUserManagerAddClaims(
        Mock<UserManager<AspNetUser>> userManager)
    {
        userManager.Setup(x => x.AddClaimsAsync(
                It.IsAny<AspNetUser>(),
                It.IsAny<IEnumerable<Claim>>()))
            .ReturnsAsync(IdentityResult.Success);
    }

    /// <summary>
    /// Sets up SignInManager mock for sign in
    /// </summary>
    public static void SetupSignInManagerSignIn(
        Mock<SignInManager<AspNetUser>> signInManager)
    {
        signInManager.Setup(x => x.SignInAsync(
                It.IsAny<AspNetUser>(),
                It.IsAny<bool>(),
                It.IsAny<string>()))
            .Returns(Task.CompletedTask);
    }

    /// <summary>
    /// Sets up SignInManager mock for sign out
    /// </summary>
    public static void SetupSignInManagerSignOut(
        Mock<SignInManager<AspNetUser>> signInManager)
    {
        signInManager.Setup(x => x.SignOutAsync())
            .Returns(Task.CompletedTask);
    }

    /// <summary>
    /// Creates a mock RoleManager for testing
    /// </summary>
    public static Mock<RoleManager<AspNetRole>> CreateMockRoleManager()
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
}

