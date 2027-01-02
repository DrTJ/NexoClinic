using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Encodings.Web;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Authorization;
using System.Security.Claims;

namespace RoyaClinic.Website.Controllers
{
    [AllowAnonymous]
    [RoyaClinic.Website.Filters.AllowWithoutSubscription]
    public class AccountController : Controller
    {
        private readonly UserManager<AspNetUser> _userManager;
        private readonly SignInManager<AspNetUser> _signInManager;
        private readonly RoleManager<AspNetRole> _roleManager;
        private readonly ILogger<AccountController> _logger;
        private readonly IEmailService _emailService;

        public AccountController(
            UserManager<AspNetUser> userManager,
            SignInManager<AspNetUser> signInManager,
            RoleManager<AspNetRole> roleManager,
            ILogger<AccountController> logger,
            IEmailService emailService)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _logger = logger;
            _emailService = emailService;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (ModelState.IsValid)
            {
                // The form asks for an email, which can differ from the user name.
                var user = await _userManager.FindByEmailAsync(model.Email);
                var result = user == null
                    ? Microsoft.AspNetCore.Identity.SignInResult.Failed
                    : await _signInManager.PasswordSignInAsync(
                        user,
                        model.Password,
                        model.RememberMe,
                        lockoutOnFailure: true);

                if (result.Succeeded)
                {
                    _logger.LogInformation("User logged in.");
                    return RedirectToLocal(returnUrl);
                }
                else
                {
                    ModelState.AddModelError(string.Empty, "ایمیل یا رمز عبور درست نیست. بعد از چند تلاش نادرست، حساب ۵ دقیقه بسته می‌شود");
                    return View(model);
                }
            }

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Register()
        {
            if (await _userManager.Users.AnyAsync())
            {
                return RegistrationClosed();
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            // Self-registration only exists to create the first administrator of a new
            // installation. After that, administrators add users in Role Management.
            var isFirstUser = !await _userManager.Users.AnyAsync();
            if (!isFirstUser)
            {
                return RegistrationClosed();
            }

            if (ModelState.IsValid)
            {
                var user = new AspNetUser
                {
                    UserName = model.UserName,
                    Email = model.Email,
                    PhoneNumber = model.PhoneNumber,
                    EmailConfirmed = true // For simplicity, auto-confirm emails
                };

                var result = await _userManager.CreateAsync(user, model.Password);

                if (result.Succeeded)
                {
                    _logger.LogInformation("User created a new account with password.");

                    if (isFirstUser)
                    {
                        // The first user runs the system: administrator and super admin
                        foreach (var role in new[] { AuthorizationConstants.AdminRole, AuthorizationConstants.SuperAdminRole })
                        {
                            if (!await _roleManager.RoleExistsAsync(role))
                            {
                                await _roleManager.CreateAsync(new AspNetRole { Name = role, NormalizedName = role.ToUpperInvariant() });
                            }
                            await _userManager.AddToRoleAsync(user, role);
                        }
                        _logger.LogInformation("First user {Email} has been made administrator and super admin.", user.Email);
                    }

                    // Store first and last name as claims (employee onboarding will create the Employee record later)
                    await _userManager.AddClaimsAsync(user, new[]
                    {
                        new Claim(ClaimTypes.GivenName, model.FirstName),
                        new Claim(ClaimTypes.Surname, model.LastName)
                    });

                    await _signInManager.SignInAsync(user, isPersistent: false);
                    return RedirectToAction("Index", "Home");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            _logger.LogInformation("User logged out.");
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // GET: Account/ConfirmEmail, from the email to a new patient
        [HttpGet]
        public async Task<IActionResult> ConfirmEmail(string? userId, string? code)
        {
            var user = string.IsNullOrEmpty(userId) ? null : await _userManager.FindByIdAsync(userId);
            var confirmed = false;
            if (user != null && !string.IsNullOrEmpty(code))
            {
                try
                {
                    confirmed = (await _userManager.ConfirmEmailAsync(user, Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code)))).Succeeded;
                }
                catch (FormatException)
                {
                    // Not a link that we sent.
                }
            }
            TempData[confirmed ? "SuccessMessage" : "ErrorMessage"] = confirmed ? "ایمیل شما تأیید شد" : "این پیوند درست نیست یا زمان آن گذشته است";
            return User.IsInRole(AuthorizationConstants.PatientRole) ? RedirectToAction("Profile", "MyHealth") : RedirectToAction(nameof(Login));
        }

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.FindByEmailAsync(model.Email);
                if (user == null || !(await _userManager.IsEmailConfirmedAsync(user)))
                {
                    // Don't reveal that the user does not exist or is not confirmed
                    // This prevents user enumeration attacks
                    return RedirectToAction(nameof(ForgotPasswordConfirmation));
                }

                // Generate password reset token
                var code = await _userManager.GeneratePasswordResetTokenAsync(user);
                code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));

                var callbackUrl = Url.Action(
                    action: nameof(ResetPassword),
                    controller: "Account",
                    values: new { code, email = user.Email },
                    protocol: Request.Scheme);

                // Send email
                var emailBody = $@"
                    <div style='font-family: Tahoma, Arial, sans-serif; direction: rtl; text-align: right;'>
                        <h2>بازنشانی رمز عبور</h2>
                        <p>سلام،</p>
                        <p>برای بازنشانی رمز عبور خود، لطفاً روی لینک زیر کلیک کنید:</p>
                        <p><a href='{HtmlEncoder.Default.Encode(callbackUrl ?? "")}' style='background-color: #3F6593; color: white; padding: 10px 20px; text-decoration: none; border-radius: 5px; display: inline-block;'>بازنشانی رمز عبور</a></p>
                        <p>یا لینک زیر را در مرورگر خود کپی کنید:</p>
                        <p style='word-break: break-all;'>{HtmlEncoder.Default.Encode(callbackUrl ?? "")}</p>
                        <p>اگر شما این درخواست را نکرده‌اید، لطفاً این ایمیل را نادیده بگیرید.</p>
                        <p>با تشکر،<br/>تیم نکسو کلینیک</p>
                    </div>";

                try
                {
                    await _emailService.SendEmailAsync(user.Email ?? "", "بازنشانی رمز عبور - نکسو کلینیک", emailBody);
                }
                catch (EmailException ex)
                {
                    // The page must not say whether the account exists, so the administrator finds this in the log.
                    _logger.LogError("A password reset email was not sent: {Reason}", ex.Message);
                }
                return RedirectToAction(nameof(ForgotPasswordConfirmation));
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult ForgotPasswordConfirmation()
        {
            return View();
        }

        [HttpGet]
        public IActionResult ResetPassword(string? code = null, string? email = null)
        {
            if (code == null)
            {
                return BadRequest("کد بازنشانی رمز عبور الزامی است.");
            }

            var model = new ResetPasswordViewModel
            {
                Code = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code)),
                Email = email ?? string.Empty
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                // Don't reveal that the user does not exist
                return RedirectToAction(nameof(ResetPasswordConfirmation));
            }

            var result = await _userManager.ResetPasswordAsync(user, model.Code, model.NewPassword);
            if (result.Succeeded)
            {
                _logger.LogInformation("Password reset successful for user {Email}", model.Email);
                return RedirectToAction(nameof(ResetPasswordConfirmation));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult ResetPasswordConfirmation()
        {
            return View();
        }

        private IActionResult RegistrationClosed()
        {
            TempData["ErrorMessage"] = "ثبت نام عمومی غیرفعال است. برای ایجاد حساب با مدیر سیستم تماس بگیرید.";
            return RedirectToAction(nameof(Login));
        }

        private IActionResult RedirectToLocal(string? returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            else
            {
                return RedirectToAction("Index", "Home");
            }
        }
    }
}
