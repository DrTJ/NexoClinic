using Microsoft.AspNetCore.Authorization;
using RoyaClinic.Website.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.ClinicStaffPolicy)]
    public class InsuranceTypeController : Controller
    {
        private readonly ClinicDataContext _context;

        public InsuranceTypeController(ClinicDataContext context)
        {
            _context = context;
        }

        // GET: InsuranceType
        public async Task<IActionResult> Index()
        {
            return View(await _context.InsuranceTypes.OrderBy(it => it.InsuranceTypeTitle).ToListAsync());
        }

        // GET: InsuranceType/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var insuranceType = await _context.InsuranceTypes
                .Include(it => it.Insurances)
                .FirstOrDefaultAsync(m => m.InsuranceTypeId == id);
            
            if (insuranceType == null)
            {
                return NotFound();
            }

            return View(insuranceType);
        }

        // GET: InsuranceType/Create
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public IActionResult Create()
        {
            return View();
        }

        // POST: InsuranceType/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Create([Bind("InsuranceTypeId,InsuranceTypeTitle,CreatedBy")] InsuranceType insuranceType)
        {
            if (ModelState.IsValid)
            {
                insuranceType.CreatedAt = DateTime.UtcNow;
                _context.Add(insuranceType);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "نوع بیمه با موفقیت ایجاد شد.";
                return RedirectToAction(nameof(Index));
            }
            return View(insuranceType);
        }

        // GET: InsuranceType/Edit/5
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var insuranceType = await _context.InsuranceTypes.FindAsync(id);
            if (insuranceType == null)
            {
                return NotFound();
            }
            return View(insuranceType);
        }

        // POST: InsuranceType/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Edit(int id, [Bind("InsuranceTypeId,InsuranceTypeTitle,UpdatedBy")] InsuranceType insuranceType)
        {
            if (id != insuranceType.InsuranceTypeId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var existing = await _context.InsuranceTypes.FindAsync(id);
                    if (existing == null)
                    {
                        return NotFound();
                    }

                    existing.InsuranceTypeTitle = insuranceType.InsuranceTypeTitle;
                    existing.UpdatedAt = DateTime.UtcNow;
                    existing.UpdatedBy = insuranceType.UpdatedBy;

                    _context.Update(existing);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "نوع بیمه با موفقیت ویرایش شد.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!InsuranceTypeExists(insuranceType.InsuranceTypeId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            return View(insuranceType);
        }

        // POST: InsuranceType/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var insuranceType = await _context.InsuranceTypes
                    .Include(it => it.Insurances)
                    .FirstOrDefaultAsync(it => it.InsuranceTypeId == id);
                
                if (insuranceType != null)
                {
                    if (insuranceType.Insurances != null && insuranceType.Insurances.Any())
                    {
                        TempData["ErrorMessage"] = $"نمی‌توان نوع بیمه '{insuranceType.InsuranceTypeTitle}' را حذف کرد زیرا بیمه‌هایی با این نوع وجود دارند.";
                        return RedirectToAction(nameof(Index));
                    }

                    _context.InsuranceTypes.Remove(insuranceType);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"نوع بیمه '{insuranceType.InsuranceTypeTitle}' با موفقیت حذف شد.";
                }
                else
                {
                    TempData["ErrorMessage"] = "نوع بیمه یافت نشد.";
                }
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "خطایی در حذف نوع بیمه رخ داد.";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool InsuranceTypeExists(int id)
        {
            return _context.InsuranceTypes.Any(e => e.InsuranceTypeId == id);
        }
    }
}

