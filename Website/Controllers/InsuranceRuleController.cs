using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Models;

namespace RoyaClinic.Website.Controllers
{
    /// <summary>Where a clinic says what each insurance pays.</summary>
    [Authorize(Policy = AuthorizationConstants.AdminOnlyPolicy)]
    public class InsuranceRuleController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly ClinicScope _scope;

        public InsuranceRuleController(ClinicDataContext context, ClinicScope scope)
        {
            _context = context;
            _scope = scope;
        }

        // GET: InsuranceRule
        public async Task<IActionResult> Index()
        {
            if (_scope.ClinicId == null)
            {
                TempData["ErrorMessage"] = "اول یک کلینیک انتخاب کنید";
                return RedirectToAction("Index", "Clinic");
            }
            var rules = await _context.InsuranceRules.AsNoTracking().Include(r => r.Insurance).Include(r => r.ComplementaryInsurance).Include(r => r.Service).ToListAsync();
            var general = rules.Where(r => r.ServiceId == null).ToList();
            var basic = await _context.Insurances.Where(i => i.InsuranceTypeId != 2 && i.IsActive && !i.IsDeleted || i.Patients.Any(p => !p.IsDeleted))
                .Select(i => new { Id = i.InsuranceId, i.InsuranceName, Patients = i.Patients.Count(p => !p.IsDeleted) }).ToListAsync();
            var supplementary = await _context.ComplementaryInsurances.Where(i => i.IsActive && !i.IsDeleted || i.Patients.Any(p => !p.IsDeleted))
                .Select(i => new { Id = i.ComplementaryInsuranceId, i.InsuranceName, Patients = i.Patients.Count(p => !p.IsDeleted) }).ToListAsync();
            return View(new InsuranceRulesViewModel
            {
                // The ones that matter to this clinic come first.
                Basic = basic.Select(i => new InsurerRow(i.Id, i.InsuranceName, i.Patients, general.LastOrDefault(r => r.InsuranceId == i.Id)?.Percent))
                    .OrderByDescending(r => r.Patients).ThenByDescending(r => r.Percent != null).ThenBy(r => r.Name).ToList(),
                Supplementary = supplementary.Select(i => new InsurerRow(i.Id, i.InsuranceName, i.Patients, general.LastOrDefault(r => r.ComplementaryInsuranceId == i.Id)?.Percent))
                    .OrderByDescending(r => r.Patients).ThenByDescending(r => r.Percent != null).ThenBy(r => r.Name).ToList(),
                Exceptions = rules.Where(r => r.ServiceId != null).OrderBy(r => r.Insurance?.InsuranceName ?? r.ComplementaryInsurance?.InsuranceName).ThenBy(r => r.Service!.Name).ToList(),
                Services = await _context.Services.Where(s => s.IsActive && !s.IsDeleted).OrderBy(s => s.Name).Select(s => new SelectListItem(s.Name, s.ServiceId.ToString())).ToListAsync()
            });
        }

        // POST: InsuranceRule/Save
        // Each list maps an insurance to its percentage. Empty means that it pays nothing here.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(Dictionary<long, decimal?> basic, Dictionary<int, decimal?> supplementary)
        {
            if (!ModelState.IsValid || basic.Values.Concat(supplementary.Values).Any(p => p is < 0 or > 100))
            {
                TempData["ErrorMessage"] = "درصد باید عددی بین ۰ و ۱۰۰ باشد. چیزی ذخیره نشد";
                return RedirectToAction(nameof(Index));
            }
            foreach (var (id, percent) in basic)
            {
                await Set(id, null, null, percent);
            }
            foreach (var (id, percent) in supplementary)
            {
                await Set(null, id, null, percent);
            }
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "درصد بیمه‌ها ذخیره شد. صورتحساب‌های قبلی تغییر نمی‌کنند";
            return RedirectToAction(nameof(Index));
        }

        // POST: InsuranceRule/SaveException
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveException(string? insurer, long serviceId, decimal? percent)
        {
            // "b" and a number for a basic insurance, and "s" for a supplementary one.
            var number = insurer?.Length > 1 && int.TryParse(insurer[1..], out var n) ? n : 0;
            long? basic = insurer?[0] == 'b' ? number : null;
            int? supplementary = insurer?[0] == 's' ? number : null;
            if (!ModelState.IsValid || percent is null or < 0 or > 100 || !await _context.Services.AnyAsync(s => s.ServiceId == serviceId)
                || !(basic != null && await _context.Insurances.AnyAsync(i => i.InsuranceId == basic)
                    || supplementary != null && await _context.ComplementaryInsurances.AnyAsync(i => i.ComplementaryInsuranceId == supplementary)))
            {
                TempData["ErrorMessage"] = "بیمه، خدمت و درصدی بین ۰ و ۱۰۰ را وارد کنید";
                return RedirectToAction(nameof(Index));
            }
            await Set(basic, supplementary, serviceId, percent);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "استثنا ذخیره شد";
            return RedirectToAction(nameof(Index));
        }

        // POST: InsuranceRule/DeleteException/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteException(int id)
        {
            if (await _context.InsuranceRules.FirstOrDefaultAsync(r => r.InsuranceRuleId == id && r.ServiceId != null) is not { } rule)
            {
                return NotFound();
            }
            _context.InsuranceRules.Remove(rule);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "استثنا حذف شد. این خدمت حالا درصد عمومی بیمه را دارد";
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Leaves one rule with this percentage, or none if it is empty.</summary>
        private async Task Set(long? basic, int? supplementary, long? serviceId, decimal? percent)
        {
            var rules = await _context.InsuranceRules
                .Where(r => r.InsuranceId == basic && r.ComplementaryInsuranceId == supplementary && r.ServiceId == serviceId).OrderByDescending(r => r.InsuranceRuleId).ToListAsync();
            _context.InsuranceRules.RemoveRange(rules.Skip(percent == null ? 0 : 1));
            if (percent == null || rules.FirstOrDefault()?.Percent == percent)
            {
                return;
            }
            var rule = rules.FirstOrDefault();
            if (rule == null)
            {
                rule = new InsuranceRule { InsuranceId = basic, ComplementaryInsuranceId = supplementary, ServiceId = serviceId };
                _context.InsuranceRules.Add(rule);
            }
            (rule.Percent, rule.UpdatedAt, rule.UpdatedBy) = (percent.Value, DateTime.UtcNow, long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!));
        }
    }
}
