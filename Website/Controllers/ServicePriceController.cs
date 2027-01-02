using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Models;
using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.Controllers
{
    /// <summary>Lets the super admin set different prices per clinic and per patient.</summary>
    [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
    public class ServicePriceController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly MoneyService _money;
        private readonly AuditService _auditService;

        public ServicePriceController(ClinicDataContext context, MoneyService money, AuditService auditService)
        {
            _context = context;
            _money = money;
            _auditService = auditService;
        }

        // GET: ServicePrice
        public async Task<IActionResult> Index(long? serviceId, int? clinicId, long? patientId)
        {
            var prices = _context.ServicePrices
                .Include(p => p.Service).Include(p => p.Clinic).Include(p => p.Patient)
                .AsNoTracking();
            if (serviceId.HasValue) prices = prices.Where(p => p.ServiceId == serviceId);
            if (clinicId.HasValue) prices = prices.Where(p => p.ClinicId == clinicId);
            if (patientId.HasValue) prices = prices.Where(p => p.PatientId == patientId);

            await LoadLists(serviceId, clinicId, patientId);
            return View(await prices.OrderBy(p => p.Service.Name).ThenBy(p => p.ClinicId).ThenBy(p => p.PatientId).ToListAsync());
        }

        // GET: ServicePrice/Create
        public async Task<IActionResult> Create(long? serviceId, int? clinicId, long? patientId)
        {
            var model = new ServicePriceFormViewModel { ServiceId = serviceId ?? 0, ClinicId = clinicId, PatientId = patientId };
            await LoadLists(model.ServiceId, model.ClinicId, model.PatientId);
            return View("Form", model);
        }

        // GET: ServicePrice/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var price = await _context.ServicePrices.FindAsync(id);
            if (price == null)
            {
                return NotFound();
            }
            await LoadLists(price.ServiceId, price.ClinicId, price.PatientId);
            return View("Form", new ServicePriceFormViewModel
            {
                Id = price.ServicePriceId, ServiceId = price.ServiceId, ClinicId = price.ClinicId,
                PatientId = price.PatientId, Price = price.Price, IsActive = price.IsActive
            });
        }

        // POST: ServicePrice/Save
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(ServicePriceFormViewModel model, int? currencyId)
        {
            var price = model.Id.HasValue ? await _context.ServicePrices.FindAsync(model.Id.Value) : null;
            if (model.Id.HasValue && price == null)
            {
                return NotFound();
            }
            model.Price = _money.ToStored(model.Price, price?.Price, currencyId);

            if (model.ClinicId == null && model.PatientId == null)
            {
                ModelState.AddModelError("", "یک کلینیک یا یک بیمار انتخاب کنید. قیمت عمومی در صفحه خدمات تنظیم می‌شود");
            }
            if (!await _context.Services.AnyAsync(s => s.ServiceId == model.ServiceId))
            {
                ModelState.AddModelError(nameof(model.ServiceId), "خدمت را انتخاب کنید");
            }
            if (await _context.ServicePrices.AnyAsync(p => p.ServicePriceId != model.Id && p.ServiceId == model.ServiceId
                && p.ClinicId == model.ClinicId && p.PatientId == model.PatientId))
            {
                ModelState.AddModelError("", "برای این خدمت، کلینیک و بیمار قبلاً قیمتی ثبت شده است. همان را ویرایش کنید");
            }

            if (!ModelState.IsValid)
            {
                await LoadLists(model.ServiceId, model.ClinicId, model.PatientId);
                return View("Form", model);
            }

            var old = price == null ? null : Describe(price);
            if (price == null)
            {
                price = new ServicePrice { CreatedAt = DateTime.UtcNow, CreatedBy = GetCurrentUserId() };
                _context.ServicePrices.Add(price);
            }
            else
            {
                price.UpdatedAt = DateTime.UtcNow;
                price.UpdatedBy = GetCurrentUserId();
            }
            price.ServiceId = model.ServiceId;
            price.ClinicId = model.ClinicId;
            price.PatientId = model.PatientId;
            price.Price = model.Price;
            price.IsActive = model.IsActive;
            await _context.SaveChangesAsync();
            await _auditService.LogEntityChange("ServicePrice", price.ServicePriceId.ToString(),
                old == null ? "Create" : "Update", old, Describe(price), "ServicePrices");

            TempData["SuccessMessage"] = "قیمت ویژه ذخیره شد";
            return RedirectToAction(nameof(Index));
        }

        // POST: ServicePrice/Toggle/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int id)
        {
            var price = await _context.ServicePrices.FindAsync(id);
            if (price == null)
            {
                return NotFound();
            }
            var old = Describe(price);
            price.IsActive = !price.IsActive;
            price.UpdatedAt = DateTime.UtcNow;
            price.UpdatedBy = GetCurrentUserId();
            await _context.SaveChangesAsync();
            await _auditService.LogEntityChange("ServicePrice", id.ToString(), "Update", old, Describe(price), "ServicePrices");

            TempData["SuccessMessage"] = price.IsActive ? "قیمت ویژه فعال شد" : "قیمت ویژه غیرفعال شد";
            return RedirectToAction(nameof(Index));
        }

        // POST: ServicePrice/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var price = await _context.ServicePrices.FindAsync(id);
            if (price != null)
            {
                _context.ServicePrices.Remove(price);
                await _context.SaveChangesAsync();
                await _auditService.LogEntityChange("ServicePrice", id.ToString(), "Delete", Describe(price), null, "ServicePrices");
                TempData["SuccessMessage"] = "قیمت ویژه حذف شد";
            }
            return RedirectToAction(nameof(Index));
        }

        private static string Describe(ServicePrice p) =>
            $"Service {p.ServiceId}, clinic {p.ClinicId?.ToString() ?? "any"}, patient {p.PatientId?.ToString() ?? "any"}: " +
            $"{p.Price} Toman, {(p.IsActive ? "active" : "inactive")}";

        private async Task LoadLists(long? serviceId, int? clinicId, long? patientId)
        {
            ViewBag.Services = (await _context.Services.Where(s => s.IsActive || s.ServiceId == serviceId).OrderBy(s => s.Name).ToListAsync())
                .Select(s => new SelectListItem($"{s.Name} ({_money.Format(s.Price)})", s.ServiceId.ToString(), s.ServiceId == serviceId)).ToList();
            ViewBag.Clinics = (await _context.Clinics.Where(c => !c.IsDeleted || c.ClinicId == clinicId).OrderBy(c => c.ClinicTitle).ToListAsync())
                .Select(c => new SelectListItem(c.ClinicTitle, c.ClinicId.ToString(), c.ClinicId == clinicId)).ToList();
            ViewBag.Patients = (await _context.Patients.Where(p => !p.IsDeleted || p.PatientId == patientId)
                    .OrderBy(p => p.FirstName).ThenBy(p => p.LastName)
                    .Select(p => new { p.PatientId, p.FirstName, p.LastName, p.PatientCode }).ToListAsync())
                .Select(p => new SelectListItem($"{p.FirstName} {p.LastName} ({p.PatientCode})", p.PatientId.ToString(), p.PatientId == patientId)).ToList();
        }

        private long GetCurrentUserId() =>
            long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new InvalidOperationException("The signed-in user has no ID."));
    }
}
