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
    /// <summary>The pages of a signed-in patient: their own records, from every clinic that knows them.</summary>
    [Authorize(Policy = AuthorizationConstants.PatientOnlyPolicy)]
    [AllowWithoutSubscription]
    public class MyHealthController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly UserManager<AspNetUser> _users;
        private readonly SignInManager<AspNetUser> _signIn;
        private readonly PatientAccountService _patients;
        private readonly AccountEmails _emails;
        private readonly FileStorageService _files;

        public MyHealthController(ClinicDataContext context, UserManager<AspNetUser> users, SignInManager<AspNetUser> signIn,
            PatientAccountService patients, AccountEmails emails, FileStorageService files)
        {
            _context = context;
            _users = users;
            _signIn = signIn;
            _patients = patients;
            _emails = emails;
            _files = files;
        }

        private async Task<AspNetUser> Me() => (await _users.GetUserAsync(User))!;

        private async Task<PatientAccess> Access() => await _patients.Access(await Me());

        // GET: MyHealth
        public async Task<IActionResult> Index()
        {
            var access = await Access();
            return View(new MyHealthViewModel
            {
                Access = access, Upcoming = await _patients.Upcoming(access), Records = await _patients.History(access), Referrals = await _patients.Referrals(access)
            });
        }

        // GET: MyHealth/History
        public async Task<IActionResult> History(int? clinicId, RecordKind? kind)
        {
            var access = await Access();
            return View(new MyHealthViewModel
            {
                Access = access, ClinicId = clinicId, Kind = kind, ConfidentialFiles = await _patients.ConfidentialFiles(access),
                Records = (await _patients.History(access)).Where(r => (clinicId == null || r.Clinic.ClinicId == clinicId) && (kind == null || r.Kind == kind)).ToList()
            });
        }

        // GET: MyHealth/Visit/5
        public async Task<IActionResult> Visit(long id)
        {
            var access = await Access();
            if (await _patients.FindVisit(access, id) is not { } visit)
            {
                return NotFound();
            }
            ViewBag.Clinic = access.Records[visit.PatientId].Title;
            return View(visit);
        }

        // GET: MyHealth/File/5
        public async Task<IActionResult> File(long id)
        {
            if (await _patients.FindFile(await Access(), id) is not { } file || _files.GetFileInfo(file.FileName) is not { Exists: true } stored)
            {
                return NotFound();
            }
            return PhysicalFile(stored.FullName, file.MimeType, file.OriginalFileName);
        }

        // GET: MyHealth/ConfirmPhone
        public async Task<IActionResult> ConfirmPhone()
        {
            var user = await Me();
            if (user.PhoneNumberConfirmed)
            {
                return RedirectToAction(nameof(Index));
            }
            ViewBag.Phone = user.PhoneNumber;
            ViewBag.CanSend = await _patients.CanSendCodes();
            return View();
        }

        // POST: MyHealth/ConfirmPhone
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("phonecode")]
        public async Task<IActionResult> ConfirmPhone(string? code)
        {
            var user = await Me();
            if (!user.PhoneNumberConfirmed)
            {
                if (await _patients.ConfirmPhone(user, code) is string problem)
                {
                    TempData["ErrorMessage"] = problem;
                    return RedirectToAction(nameof(ConfirmPhone));
                }
                // Confirming ends the other sessions. This one stays.
                await _signIn.RefreshSignInAsync(user);
                TempData["SuccessMessage"] = "شماره موبایل شما تأیید شد";
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: MyHealth/SendCode
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("phonecode")]
        public async Task<IActionResult> SendCode()
        {
            var user = await Me();
            if (!user.PhoneNumberConfirmed)
            {
                var problem = await _patients.SendCode(user);
                TempData[problem == null ? "SuccessMessage" : "ErrorMessage"] = problem ?? "کد تازه فرستاده شد";
            }
            return RedirectToAction(nameof(ConfirmPhone));
        }

        // GET: MyHealth/Profile
        public async Task<IActionResult> Profile()
        {
            var user = await Me();
            var account = await _context.PatientAccounts.AsNoTracking().FirstOrDefaultAsync(a => a.UserId == user.Id);
            Describe(user);
            return View(account == null
                ? new PatientDetailsViewModel { Mobile = user.PhoneNumber ?? "" }
                : new PatientDetailsViewModel
                {
                    FirstName = account.FirstName, LastName = account.LastName, IdentityType = account.IdentityType, IdentityNumber = account.IdentityNumber,
                    Address = account.Address, Mobile = user.PhoneNumber ?? ""
                });
        }

        // POST: MyHealth/Profile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(PatientDetailsViewModel model)
        {
            var user = await Me();
            if (!ModelState.IsValid)
            {
                Describe(user);
                return View(model);
            }
            var account = await _context.PatientAccounts.FirstOrDefaultAsync(a => a.UserId == user.Id);
            if (account == null)
            {
                account = new PatientAccount { UserId = user.Id, CreatedAt = DateTime.UtcNow };
                _context.PatientAccounts.Add(account);
            }
            model.CopyTo(account);
            await _context.SaveChangesAsync();

            var phone = PatientAccountService.Mobile(model.Mobile)!;
            if (phone != PatientAccountService.Mobile(user.PhoneNumber))
            {
                // This also takes back the confirmation of the old number.
                await _users.SetPhoneNumberAsync(user, phone);
                await _signIn.RefreshSignInAsync(user);
                if (await _patients.SendCode(user) is string problem)
                {
                    TempData["ErrorMessage"] = problem;
                }
                return RedirectToAction(nameof(ConfirmPhone));
            }
            TempData["SuccessMessage"] = "اطلاعات شما ذخیره شد";
            return RedirectToAction(nameof(Profile));
        }

        // POST: MyHealth/SendEmail
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("phonecode")]
        public async Task<IActionResult> SendEmail()
        {
            var user = await Me();
            if (!user.EmailConfirmed)
            {
                var sent = await _emails.SendConfirmation(user, Url, Request.Scheme);
                TempData[sent ? "SuccessMessage" : "ErrorMessage"] = sent ? "پیام تأیید به ایمیل شما فرستاده شد" : "ایمیل فرستاده نشد. کمی بعد دوباره امتحان کنید";
            }
            return RedirectToAction(nameof(Profile));
        }

        private void Describe(AspNetUser user)
        {
            ViewBag.User = user;
            ViewBag.CanSendEmail = _emails.CanSend;
        }
    }
}
