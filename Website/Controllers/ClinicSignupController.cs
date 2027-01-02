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

namespace RoyaClinic.Website.Controllers
{
    /// <summary>
    /// A new clinic signs up together with its first administrator. It stays blocked until it pays or
    /// gets a trial. Its other people are added by that administrator.
    /// </summary>
    [AllowAnonymous]
    [AllowWithoutSubscription]
    public class ClinicSignupController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly ClinicScope _scope;
        private readonly UserManager<AspNetUser> _users;
        private readonly RoleManager<AspNetRole> _roles;
        private readonly SignInManager<AspNetUser> _signIn;

        public ClinicSignupController(ClinicDataContext context, ClinicScope scope, UserManager<AspNetUser> users,
            RoleManager<AspNetRole> roles, SignInManager<AspNetUser> signIn)
        {
            _context = context;
            _scope = scope;
            _users = users;
            _roles = roles;
            _signIn = signIn;
        }

        // GET: ClinicSignup
        public async Task<IActionResult> Index(int? planId) => await Refuse() ?? View(new ClinicSignupViewModel { PlanId = planId });

        // POST: ClinicSignup
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("signup")]
        public async Task<IActionResult> Index(ClinicSignupViewModel model)
        {
            if (await Refuse() is { } refused)
            {
                return refused;
            }
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            _scope.UseAllClinics();
            await using var transaction = _context.Database.IsRelational() ? await _context.Database.BeginTransactionAsync() : null;
            var user = new AspNetUser { UserName = model.Email.Trim(), Email = model.Email.Trim(), PhoneNumber = model.Mobile.Trim(), EmailConfirmed = true };
            var created = await _users.CreateAsync(user, model.Password);
            if (!created.Succeeded)
            {
                foreach (var error in created.Errors)
                {
                    ModelState.AddModelError("", error.Code switch
                    {
                        "DuplicateEmail" or "DuplicateUserName" => "با این ایمیل قبلاً حسابی ساخته شده است",
                        "InvalidUserName" => "ایمیل باید با حروف انگلیسی باشد",
                        _ when error.Code.StartsWith("Password") => "رمز باید دست‌کم ۶ نویسه و شامل حرف بزرگ، حرف کوچک، عدد و نشانه باشد",
                        _ => error.Description
                    });
                }
                return View(model);
            }

            var now = DateTime.UtcNow;
            var clinic = new Clinic { ClinicTitle = model.ClinicTitle.Trim(), Phone = model.ClinicPhone.Trim(), CreatedAt = now, CreatedBy = user.Id };
            clinic.ClinicBranches.Add(new ClinicBranch { BranchTitle = "شعبه اصلی", Address = model.Address.Trim(), CreatedAt = now, CreatedBy = user.Id });
            _context.Clinics.Add(clinic);
            await _context.SaveChangesAsync();

            user.ClinicId = clinic.ClinicId;
            await _users.UpdateAsync(user);
            if (!await _roles.RoleExistsAsync(AuthorizationConstants.AdminRole))
            {
                await _roles.CreateAsync(new AspNetRole { Name = AuthorizationConstants.AdminRole });
            }
            await _users.AddToRoleAsync(user, AuthorizationConstants.AdminRole);
            await _users.AddClaimsAsync(user, new[] { new Claim(ClaimTypes.GivenName, model.FirstName.Trim()), new Claim(ClaimTypes.Surname, model.LastName.Trim()) });
            if (transaction != null)
            {
                await transaction.CommitAsync();
            }
            await _signIn.SignInAsync(user, isPersistent: false);
            return RedirectToAction("Index", "Subscription", null, model.PlanId is int plan ? $"plan-{plan}" : null);
        }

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
