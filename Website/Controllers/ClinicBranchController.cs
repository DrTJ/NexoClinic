using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Controllers
{
    public class ClinicBranchController : Controller
    {
        private readonly ClinicDataContext _context;

        public ClinicBranchController(ClinicDataContext context)
        {
            _context = context;
        }

        // GET: ClinicBranch
        public async Task<IActionResult> Index()
        {
            var clinicBranches = await _context.ClinicBranches
                .Include(cb => cb.Clinic)
                .ToListAsync();
            return View(clinicBranches);
        }

        // GET: ClinicBranch/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var clinicBranch = await _context.ClinicBranches
                .Include(cb => cb.Clinic)
                .FirstOrDefaultAsync(m => m.ClinicBranchId == id);
            if (clinicBranch == null)
            {
                return NotFound();
            }

            return View(clinicBranch);
        }

        // GET: ClinicBranch/Create
        public async Task<IActionResult> Create()
        {
            ViewData["ClinicId"] = await _context.Clinics.ToListAsync();
            return View();
        }

        // POST: ClinicBranch/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("ClinicBranchId,ClinicId,BranchTitle,Address,Ciity,State,ZipCode,CreatedBy")] ClinicBranch clinicBranch)
        {
            if (ModelState.IsValid)
            {
                clinicBranch.CreatedAt = DateTime.UtcNow;
                _context.Add(clinicBranch);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["ClinicId"] = await _context.Clinics.ToListAsync();
            return View(clinicBranch);
        }

        // GET: ClinicBranch/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var clinicBranch = await _context.ClinicBranches.FindAsync(id);
            if (clinicBranch == null)
            {
                return NotFound();
            }
            ViewData["ClinicId"] = await _context.Clinics.ToListAsync();
            return View(clinicBranch);
        }

        // POST: ClinicBranch/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("ClinicBranchId,ClinicId,BranchTitle,Address,Ciity,State,ZipCode,CreatedBy")] ClinicBranch clinicBranch)
        {
            if (id != clinicBranch.ClinicBranchId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    clinicBranch.UpdatedAt = DateTime.UtcNow;
                    _context.Update(clinicBranch);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ClinicBranchExists(clinicBranch.ClinicBranchId))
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
            ViewData["ClinicId"] = await _context.Clinics.ToListAsync();
            return View(clinicBranch);
        }

        // POST: ClinicBranch/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var clinicBranch = await _context.ClinicBranches.FindAsync(id);
                if (clinicBranch != null)
                {
                    _context.ClinicBranches.Remove(clinicBranch);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"Clinic branch '{clinicBranch.BranchTitle}' has been deleted successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Clinic branch not found.";
                }
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "An error occurred while deleting the clinic branch.";
                // Log the exception if you have logging configured
            }

            return RedirectToAction(nameof(Index));
        }

        private bool ClinicBranchExists(int id)
        {
            return _context.ClinicBranches.Any(e => e.ClinicBranchId == id);
        }
    }
}
