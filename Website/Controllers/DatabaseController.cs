using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Services.Databases;

namespace RoyaClinic.Website.Controllers
{
    /// <summary>Lets the super admin choose the database this server uses.</summary>
    [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
    public class DatabaseController : Controller
    {
        private readonly DatabaseConnectionStore _store;
        private readonly DatabaseSetupService _setup;
        private readonly UserManager<AspNetUser> _userManager;
        private readonly SignInManager<AspNetUser> _signInManager;
        private readonly AuditService _auditService;
        private readonly ILogger<DatabaseController> _logger;

        public DatabaseController(
            DatabaseConnectionStore store, DatabaseSetupService setup, UserManager<AspNetUser> userManager,
            SignInManager<AspNetUser> signInManager, AuditService auditService, ILogger<DatabaseController> logger)
        {
            _store = store;
            _setup = setup;
            _userManager = userManager;
            _signInManager = signInManager;
            _auditService = auditService;
            _logger = logger;
        }

        // GET: Database
        public IActionResult Index()
        {
            ViewBag.ActiveId = _store.Active.Id;
            return View(_store.All);
        }

        // GET: Database/Create
        public IActionResult Create() => View("Form", new DatabaseFormViewModel());

        // GET: Database/Edit/5
        public IActionResult Edit(string id)
        {
            var connection = _store.Find(id);
            return connection == null || connection.IsFromConfiguration
                ? NotFound()
                : View("Form", DatabaseFormViewModel.From(connection));
        }

        // POST: Database/Save
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(DatabaseFormViewModel model)
        {
            var existing = string.IsNullOrEmpty(model.Id) ? null : _store.Find(model.Id);
            if (!string.IsNullOrEmpty(model.Id) && (existing == null || existing.IsFromConfiguration))
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var connection = model.ToConnection(existing);
                if (existing != null && connection.Target != existing.Target && string.IsNullOrEmpty(model.Password))
                {
                    // Otherwise the saved password could be sent to any server someone types in.
                    ModelState.AddModelError(nameof(model.Password), "با تغییر سرور یا پایگاه داده، رمز عبور را دوباره وارد کنید");
                }
                if (existing?.Id == _store.Active.Id)
                {
                    if (connection.Provider != existing.Provider || connection.Target != existing.Target)
                    {
                        ModelState.AddModelError("", "این پایگاه داده در حال استفاده است. برای استفاده از پایگاه داده دیگر، یک اتصال جدید اضافه کنید");
                    }
                    else if ((await _setup.Check(connection)).State == DatabaseState.Unreachable)
                    {
                        ModelState.AddModelError("", "با این مشخصات نمی‌توان متصل شد. تغییری ذخیره نشد");
                    }
                }

                if (ModelState.IsValid)
                {
                    _store.Save(connection);
                    await Log(existing == null ? "Create" : "Update", connection);
                    TempData["SuccessMessage"] = "اتصال ذخیره شد";
                    return RedirectToAction(nameof(Details), new { id = connection.Id });
                }
            }
            return View("Form", model);
        }

        // GET: Database/Details/5 - checks the database and shows the next step
        public async Task<IActionResult> Details(string id)
        {
            var connection = _store.Find(id);
            if (connection == null)
            {
                return NotFound();
            }
            ViewBag.Check = await _setup.Check(connection);
            ViewBag.IsActive = connection.Id == _store.Active.Id;
            ViewBag.ActiveTarget = _store.Active.Name;
            return View(connection);
        }

        // POST: Database/Prepare - creates the tables in an empty database and copies data into it
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Prepare(string id, bool copyEverything, string password)
        {
            var connection = _store.Find(id);
            if (connection == null)
            {
                return NotFound();
            }
            var user = await ConfirmPassword(password);
            if (user == null)
            {
                return RedirectToAction(nameof(Details), new { id });
            }

            try
            {
                var rows = await _setup.Prepare(connection, copyEverything, user.Id);
                await Log("Prepare", connection);
                TempData["SuccessMessage"] = $"پایگاه داده آماده شد. {rows:N0} ردیف کپی شد";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not prepare database {Name}", connection.Name);
                TempData["ErrorMessage"] = "آماده‌سازی انجام نشد و چیزی کپی نشد. جزئیات در گزارش خطای سرور ثبت شد";
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Database/Activate
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activate(string id, string password)
        {
            var connection = _store.Find(id);
            if (connection == null)
            {
                return NotFound();
            }
            if (await ConfirmPassword(password) == null)
            {
                return RedirectToAction(nameof(Details), new { id });
            }
            // Never switch to a database that nobody could sign in to and switch back from.
            if ((await _setup.Check(connection)).State != DatabaseState.Ready)
            {
                TempData["ErrorMessage"] = "این پایگاه داده آماده استفاده نیست";
                return RedirectToAction(nameof(Details), new { id });
            }

            await Log("Activate", connection);
            _store.Activate(connection.Id);
            _logger.LogWarning("The active database is now {Name} ({Target})", connection.Name, connection.Target);

            await _signInManager.SignOutAsync();
            TempData["SuccessMessage"] = $"پایگاه داده به {connection.Name} تغییر کرد. دوباره وارد شوید";
            return RedirectToAction("Login", "Account");
        }

        // POST: Database/Delete - forgets the connection; the database itself is untouched
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var connection = _store.Find(id);
            if (connection == null || connection.IsFromConfiguration || connection.Id == _store.Active.Id)
            {
                TempData["ErrorMessage"] = "این اتصال قابل حذف نیست";
                return RedirectToAction(nameof(Index));
            }
            _store.Delete(id);
            await Log("Delete", connection);
            TempData["SuccessMessage"] = "اتصال حذف شد. خود پایگاه داده تغییری نکرد";
            return RedirectToAction(nameof(Index));
        }

        private async Task<AspNetUser?> ConfirmPassword(string? password)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user != null && (await _signInManager.CheckPasswordSignInAsync(user, password ?? "", lockoutOnFailure: true)).Succeeded)
            {
                return user;
            }
            TempData["ErrorMessage"] = "رمز عبور شما درست نیست";
            return null;
        }

        private Task Log(string action, DatabaseConnection connection) =>
            _auditService.LogEntityChange("DatabaseConnection", connection.Id, action, null,
                $"{connection.Name}: {connection.Provider}, {connection.Target}");
    }
}
