using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Filters;
using RoyaClinic.Website.Models;
using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.Controllers
{
    /// <summary>Patients sign up by themselves, without belonging to a clinic.</summary>
    [AllowAnonymous]
    [AllowWithoutSubscription]
    public class PatientSignupController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly UserManager<AspNetUser> _users;
        private readonly RoleManager<AspNetRole> _roles;
        private readonly SignInManager<AspNetUser> _signIn;
        private readonly PatientAccountService _patients;
        private readonly AccountEmails _emails;

        public PatientSignupController(ClinicDataContext context, UserManager<AspNetUser> users, RoleManager<AspNetRole> roles,
            SignInManager<AspNetUser> signIn, PatientAccountService patients, AccountEmails emails)
        {
            _context = context;
            _users = users;
            _roles = roles;
            _signIn = signIn;
            _patients = patients;
            _emails = emails;
        }

        // GET: PatientSignup
        public async Task<IActionResult> Index() => await Refuse() ?? View(new PatientSignupViewModel());

        // POST: PatientSignup/Start, from the home page. It only fills in the form: a phone number does not belong in an address.
        [HttpPost]
        public async Task<IActionResult> Start(string? mobile) =>
            await Refuse() ?? View(nameof(Index), new PatientSignupViewModel { Mobile = mobile ?? "" });

        // POST: PatientSignup
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("signup")]
        public async Task<IActionResult> Index(PatientSignupViewModel model)
        {
            if (await Refuse() is { } refused)
            {
                return refused;
            }
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var email = model.Email.Trim();
            await using (var transaction = _context.Database.IsRelational() ? await _context.Database.BeginTransactionAsync() : null)
            {
                var user = new AspNetUser { UserName = email, Email = email, PhoneNumber = PatientAccountService.Mobile(model.Mobile) };
                var created = await _users.CreateAsync(user, model.Password);
                if (!created.Succeeded)
                {
                    foreach (var message in created.Errors.Select(Persian).Distinct())
                    {
                        ModelState.AddModelError("", message);
                    }
                    return View(model);
                }
                if (!await _roles.RoleExistsAsync(AuthorizationConstants.PatientRole))
                {
                    await _roles.CreateAsync(new AspNetRole { Name = AuthorizationConstants.PatientRole });
                }
                await _users.AddToRoleAsync(user, AuthorizationConstants.PatientRole);
                await _users.AddClaimsAsync(user, new[] { new Claim(ClaimTypes.GivenName, model.FirstName.Trim()), new Claim(ClaimTypes.Surname, model.LastName.Trim()) });
                var account = new PatientAccount { UserId = user.Id, CreatedAt = DateTime.UtcNow };
                model.CopyTo(account);
                _context.PatientAccounts.Add(account);
                await _context.SaveChangesAsync();
                if (transaction != null)
                {
                    await transaction.CommitAsync();
                }
            }

            // The account exists now, whatever happens to the messages.
            var patient = (await _users.FindByEmailAsync(email))!;
            await _emails.SendConfirmation(patient, Url, Request.Scheme);
            if (await _patients.SendCode(patient) is string problem)
            {
                TempData["ErrorMessage"] = problem;
            }
            await _signIn.SignInAsync(patient, isPersistent: false);
            return RedirectToAction("ConfirmPhone", "MyHealth");
        }

        private static string Persian(IdentityError error) => error.Code switch
        {
            "DuplicateEmail" or "DuplicateUserName" => "با این ایمیل قبلاً حسابی ساخته شده است",
            "InvalidUserName" => "ایمیل باید با حروف انگلیسی باشد",
            _ when error.Code.StartsWith("Password") => "رمز باید دست‌کم ۶ نویسه و شامل حرف بزرگ، حرف کوچک، عدد و نشانه باشد",
            _ => error.Description
        };

        private async Task<IActionResult?> Refuse()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }
            // On a new installation, the first person must become the super admin instead.
            return await _users.Users.AnyAsync() ? null : RedirectToAction("Register", "Account");
        }
    }
}
