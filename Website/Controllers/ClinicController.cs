using Microsoft.AspNetCore.Authorization;
using RoyaClinic.Website.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Filters;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.AdminOnlyPolicy)]
    public class ClinicController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly ClinicScope _scope;
        private readonly ClinicBranchService _branches;
        private readonly UserManager<AspNetUser> _users;
        private readonly SignInManager<AspNetUser> _signIn;

        public ClinicController(ClinicDataContext context, ClinicScope scope, ClinicBranchService branches,
            UserManager<AspNetUser> users, SignInManager<AspNetUser> signIn)
        {
            _context = context;
            _scope = scope;
            _branches = branches;
            _users = users;
            _signIn = signIn;
        }

        // An administrator only sees and renames their own clinic.
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (User.IsInRole(AuthorizationConstants.SuperAdminRole))
            {
                _scope.UseAllClinics();
            }
        }

        // POST: Clinic/Choose/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Choose(int id)
        {
            if (!await _context.Clinics.AnyAsync(c => c.ClinicId == id && !c.IsDeleted))
            {
                return NotFound();
            }
            await WorkIn(id);
            return RedirectToAction("Dashboard", "Home");
        }

        private async Task WorkIn(int clinicId)
        {
            var user = (await _users.GetUserAsync(User))!;
            user.ClinicId = clinicId;
            await _users.UpdateAsync(user);
            _branches.ClearClinicBranchSelection();
            await _signIn.RefreshSignInAsync(user);
        }

        // GET: Clinic
        public async Task<IActionResult> Index()
        {
            return View(await _context.Clinics.ToListAsync());
        }

        // GET: Clinic/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var clinic = await _context.Clinics
                .FirstOrDefaultAsync(m => m.ClinicId == id);
            if (clinic == null)
            {
                return NotFound();
            }

            return View(clinic);
        }

        // GET: Clinic/Create
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public IActionResult Create()
        {
            return View();
        }

        // POST: Clinic/Create
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("ClinicId,ClinicTitle,CreatedBy")] Clinic clinic)
        {
            if (ModelState.IsValid)
            {
                clinic.CreatedAt = DateTime.UtcNow;
                // Appointments, visits and bills all need a branch.
                clinic.ClinicBranches.Add(new ClinicBranch { BranchTitle = "شعبه اصلی", CreatedAt = clinic.CreatedAt, CreatedBy = clinic.CreatedBy });
                _context.Add(clinic);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "کلینیک اضافه شد. کاربران آن تا دادن اشتراک یا دوره آزمایشی نمی‌توانند کار کنند";
                if (_scope.ClinicId == null)
                {
                    await WorkIn(clinic.ClinicId);
                }
                return RedirectToAction(nameof(Index));
            }
            return View(clinic);
        }

        // GET: Clinic/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var clinic = await _context.Clinics.FindAsync(id);
            if (clinic == null)
            {
                return NotFound();
            }
            return View(clinic);
        }

        // POST: Clinic/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("ClinicId,ClinicTitle,CreatedBy")] Clinic clinic)
        {
            if (id != clinic.ClinicId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    clinic.UpdatedAt = DateTime.UtcNow;
                    _context.Update(clinic);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ClinicExists(clinic.ClinicId))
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
            return View(clinic);
        }

        // POST: Clinic/Delete/5
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var clinic = await _context.Clinics.FindAsync(id);
                if (clinic != null)
                {
                    _context.Clinics.Remove(clinic);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"Clinic '{clinic.ClinicTitle}' has been deleted successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Clinic not found.";
                }
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "An error occurred while deleting the clinic.";
                // Log the exception if you have logging configured
            }

            return RedirectToAction(nameof(Index));
        }

        private bool ClinicExists(int id)
        {
            return _context.Clinics.Any(e => e.ClinicId == id);
        }
    }
}
