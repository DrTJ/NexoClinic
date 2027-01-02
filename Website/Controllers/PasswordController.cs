using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Filters;
using RoyaClinic.Website.Models;

namespace RoyaClinic.Website.Controllers
{
    /// <summary>
    /// Everybody can change their own password. It is not in AccountController, because that one is
    /// open to people who are not signed in.
    /// </summary>
    [Authorize]
    [AllowWithoutSubscription]
    public class PasswordController : Controller
    {
        private readonly UserManager<AspNetUser> _users;
        private readonly SignInManager<AspNetUser> _signIn;

        public PasswordController(UserManager<AspNetUser> users, SignInManager<AspNetUser> signIn)
        {
            _users = users;
            _signIn = signIn;
        }

        // GET: Password
        public IActionResult Index() => View(new ChangePasswordViewModel());

        // POST: Password
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid || await _users.GetUserAsync(User) is not { } user)
            {
                return View(model);
            }
            // Guessing here counts like guessing on the sign-in page.
            var check = await _signIn.CheckPasswordSignInAsync(user, model.CurrentPassword, lockoutOnFailure: true);
            if (!check.Succeeded)
            {
                ModelState.AddModelError(nameof(model.CurrentPassword), check.IsLockedOut ? "تلاش‌های نادرست زیاد بود. کمی بعد دوباره امتحان کنید" : "رمز فعلی درست نیست");
                return View(model);
            }
            var changed = await _users.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (!changed.Succeeded)
            {
                ModelState.AddModelError(nameof(model.NewPassword), "رمز باید دست‌کم ۶ نویسه و شامل حرف بزرگ، حرف کوچک، عدد و نشانه باشد");
                return View(model);
            }
            // Other devices are signed out. This one stays.
            await _signIn.RefreshSignInAsync(user);
            TempData["SuccessMessage"] = "رمز عبور تغییر کرد";
            return RedirectToAction(nameof(Index));
        }
    }
}
