using Microsoft.AspNetCore.Authorization;
using RoyaClinic.Website.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.ClinicStaffPolicy)]
    public class GenderController : Controller
    {
        private readonly ClinicDataContext _context;

        public GenderController(ClinicDataContext context)
        {
            _context = context;
        }

        // GET: Gender
        public async Task<IActionResult> Index()
        {
            var genders = await _context.Genders
                .Include(g => g.Patients)
                .ToListAsync();
            return View(genders);
        }

        // GET: Gender/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var gender = await _context.Genders
                .Include(g => g.Patients)
                .FirstOrDefaultAsync(m => m.GenderId == id);
            if (gender == null)
            {
                return NotFound();
            }

            return View(gender);
        }

        // GET: Gender/Create
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public IActionResult Create()
        {
            return View();
        }

        // POST: Gender/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Create([Bind("GenderId,GenderName")] Gender gender)
        {
            if (ModelState.IsValid)
            {
                _context.Add(gender);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"جنسیت '{gender.GenderName}' با موفقیت ایجاد شد.";
                return RedirectToAction(nameof(Index));
            }
            return View(gender);
        }

        // GET: Gender/Edit/5
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var gender = await _context.Genders.FindAsync(id);
            if (gender == null)
            {
                return NotFound();
            }
            return View(gender);
        }

        // POST: Gender/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Edit(int id, [Bind("GenderId,GenderName")] Gender gender)
        {
            if (id != gender.GenderId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(gender);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"جنسیت '{gender.GenderName}' با موفقیت ویرایش شد.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!GenderExists(gender.GenderId))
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
            return View(gender);
        }

        // POST: Gender/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var gender = await _context.Genders
                    .Include(g => g.Patients)
                    .FirstOrDefaultAsync(g => g.GenderId == id);
                    
                if (gender != null)
                {
                    // Check if gender has any patients
                    if (gender.Patients.Any())
                    {
                        TempData["ErrorMessage"] = $"نمی‌توان جنسیت '{gender.GenderName}' را حذف کرد زیرا {gender.Patients.Count} بیمار با این جنسیت وجود دارد.";
                        return RedirectToAction(nameof(Index));
                    }
                    
                    _context.Genders.Remove(gender);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"جنسیت '{gender.GenderName}' با موفقیت حذف شد.";
                }
                else
                {
                    TempData["ErrorMessage"] = "جنسیت مورد نظر یافت نشد.";
                }
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "خطایی در حذف جنسیت رخ داد. ممکن است این جنسیت به رکوردهای دیگر مرتبط باشد.";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool GenderExists(int id)
        {
            return _context.Genders.Any(e => e.GenderId == id);
        }
    }
}


