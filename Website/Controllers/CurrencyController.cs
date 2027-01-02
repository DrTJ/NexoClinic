using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Models;
using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.Controllers
{
    /// <summary>Lets the super admin choose the money the clinic works in.</summary>
    [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
    public class CurrencyController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly MoneyService _money;

        public CurrencyController(ClinicDataContext context, MoneyService money)
        {
            _context = context;
            _money = money;
        }

        // GET: Currency
        public IActionResult Index() =>
            View(new CurrencyChangeViewModel { FromCurrencyId = _money.Current.CurrencyId });

        // POST: Currency/Review - shows real prices before and after, without changing anything
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Review(CurrencyChangeViewModel model)
        {
            Validate(model);
            if (!ModelState.IsValid)
            {
                return View("Index", model);
            }

            ViewBag.NewCurrency = new Currency
            {
                Title = model.Title.Trim(),
                ValueInToman = _money.Current.ValueInToman * model.OldAmount / model.NewAmount,
                DecimalPlaces = model.DecimalPlaces
            };
            return View(await _context.Services
                .Where(s => s.IsActive && s.Price > 0)
                .OrderBy(s => s.Price)
                .Take(20)
                .ToListAsync());
        }

        // POST: Currency/Apply
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Apply(CurrencyChangeViewModel model)
        {
            Validate(model);
            if (!ModelState.IsValid)
            {
                return View("Index", model);
            }

            var currency = await _money.Change(
                model.Title, model.OldAmount, model.NewAmount, model.DecimalPlaces, model.StartsAtUtc, GetCurrentUserId());
            TempData["SuccessMessage"] = model.StartDate.HasValue
                ? $"تغییر به {currency.Title} زمان‌بندی شد"
                : $"پول سیستم به {currency.Title} تغییر کرد";
            return RedirectToAction(nameof(Index));
        }

        // POST: Currency/Undo
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Undo()
        {
            try
            {
                var removed = await _money.UndoLastChange();
                TempData["SuccessMessage"] = $"تغییر به {removed.Title} لغو شد";
            }
            catch (InvalidOperationException)
            {
                TempData["ErrorMessage"] = "تغییری برای لغو وجود ندارد";
            }
            return RedirectToAction(nameof(Index));
        }

        private void Validate(CurrencyChangeViewModel model)
        {
            if (model.FromCurrencyId != _money.Current.CurrencyId)
            {
                ModelState.AddModelError("", "پول سیستم در این فاصله تغییر کرده است. مقادیر را دوباره بررسی کنید");
                ModelState.Remove(nameof(model.FromCurrencyId));
                model.FromCurrencyId = _money.Current.CurrencyId;
            }
            if (_money.Scheduled != null)
            {
                ModelState.AddModelError("", "یک تغییر از قبل زمان‌بندی شده است. ابتدا آن را لغو کنید");
            }
            if (model.StartsAtUtc <= DateTime.UtcNow)
            {
                ModelState.AddModelError(nameof(model.StartDate), "تاریخ شروع باید در آینده باشد. برای تغییر فوری آن را خالی بگذارید");
            }
        }

        private long GetCurrentUserId() =>
            long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new InvalidOperationException("The signed-in user has no ID."));
    }
}
