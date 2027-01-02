using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Filters;
using RoyaClinic.Website.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Services.Gateways;

namespace RoyaClinic.Website.Controllers
{
    /// <summary>Lets the super admin define what clinics can buy.</summary>
    [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
    public class PlanController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly MoneyService _money;
        private readonly AuditService _auditService;

        public PlanController(ClinicDataContext context, MoneyService money, AuditService auditService)
        {
            _context = context;
            _money = money;
            _auditService = auditService;
        }

        // GET: Plan
        public async Task<IActionResult> Index() =>
            View(await _context.Plans.AsNoTracking().OrderBy(p => p.SortOrder).ThenBy(p => p.Price).ToListAsync());

        // GET: Plan/Create
        public IActionResult Create() => View("Form", new PlanFormViewModel());

        // GET: Plan/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var plan = await _context.Plans.FindAsync(id);
            return plan == null ? NotFound() : View("Form", new PlanFormViewModel
            {
                Id = plan.PlanId, Name = plan.Name, Description = plan.Description, Price = plan.Price, Days = plan.Days,
                MaxServices = plan.MaxServices, StorageMb = plan.StorageMb, SortOrder = plan.SortOrder, IsActive = plan.IsActive
            });
        }

        // POST: Plan/Save
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(PlanFormViewModel model, int? currencyId)
        {
            var plan = model.Id.HasValue ? await _context.Plans.FindAsync(model.Id.Value) : new Plan { CreatedAt = DateTime.UtcNow };
            if (plan == null)
            {
                return NotFound();
            }
            model.Price = _money.ToStored(model.Price, model.Id.HasValue ? plan.Price : null, currencyId);
            if (model.Price < 1000)
            {
                // The payment companies refuse less. To open a clinic for free, there is the trial.
                ModelState.AddModelError(nameof(model.Price), "قیمت باید دست‌کم ۱۰۰۰ تومان باشد. برای رایگان، دوره آزمایشی بدهید");
            }
            if (!ModelState.IsValid)
            {
                return View("Form", model);
            }
            var old = model.Id.HasValue ? Describe(plan) : null;
            plan.Name = model.Name.Trim();
            plan.Description = model.Description?.Trim();
            plan.Price = model.Price;
            plan.Days = model.Days;
            plan.MaxServices = model.MaxServices;
            plan.StorageMb = model.StorageMb;
            plan.SortOrder = model.SortOrder;
            plan.IsActive = model.IsActive;
            if (old == null)
            {
                _context.Plans.Add(plan);
            }
            else
            {
                plan.UpdatedAt = DateTime.UtcNow;
            }
            await _context.SaveChangesAsync();
            await _auditService.LogEntityChange("Plan", plan.PlanId.ToString(), old == null ? "Create" : "Update", old, Describe(plan), "Plans");
            TempData["SuccessMessage"] = "اشتراک ذخیره شد. کلینیک‌هایی که قبلاً خریده‌اند، شرایط قبلی را دارند";
            return RedirectToAction(nameof(Index));
        }

        // POST: Plan/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var plan = await _context.Plans.FindAsync(id);
            if (plan == null)
            {
                return NotFound();
            }
            if (await _context.ClinicSubscriptions.IgnoreQueryFilters().AnyAsync(s => s.PlanId == id))
            {
                TempData["ErrorMessage"] = "کلینیکی این اشتراک را داشته است. آن را غیرفعال کنید تا دیگر فروخته نشود";
                return RedirectToAction(nameof(Index));
            }
            _context.Plans.Remove(plan);
            await _context.SaveChangesAsync();
            await _auditService.LogEntityChange("Plan", id.ToString(), "Delete", Describe(plan), null, "Plans");
            TempData["SuccessMessage"] = "اشتراک حذف شد";
            return RedirectToAction(nameof(Index));
        }

        private static string Describe(Plan p) =>
            $"{p.Name}: {p.Price} Toman for {p.Days} days, {p.MaxServices?.ToString() ?? "any number of"} services, " +
            $"{p.StorageMb?.ToString() ?? "unlimited"} MB, {(p.IsActive ? "active" : "inactive")}";
    }
}
