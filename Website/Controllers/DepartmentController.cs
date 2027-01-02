using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using RoyaClinic.Website.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.AdminOnlyPolicy)]
    public class DepartmentController : Controller
    {
        private readonly ClinicDataContext _context;

        public DepartmentController(ClinicDataContext context)
        {
            _context = context;
        }

        // GET: Department
        public async Task<IActionResult> Index()
        {
            var departments = await _context.Departments
                .Include(d => d.ClinicBranch)
                .ToListAsync();
            return View(departments);
        }

        // GET: Department/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var department = await _context.Departments
                .Include(d => d.ClinicBranch)
                .FirstOrDefaultAsync(m => m.DepartmentId == id);
            if (department == null)
            {
                return NotFound();
            }

            return View(department);
        }

        // GET: Department/Create
        public async Task<IActionResult> Create() => await Form(new Department());

        // POST: Department/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName(nameof(Create))]
        public async Task<IActionResult> CreatePost() => await Save(new Department());

        // GET: Department/Edit/5
        public async Task<IActionResult> Edit(long id) => await Find(id) is { } department ? await Form(department) : NotFound();

        // POST: Department/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName(nameof(Edit))]
        public async Task<IActionResult> EditPost(long id) => await Find(id) is { } department ? await Save(department) : NotFound();

        private Task<Department?> Find(long id) => _context.Departments.FirstOrDefaultAsync(d => d.DepartmentId == id);

        private async Task<IActionResult> Form(Department department)
        {
            var branches = await _context.ClinicBranches.Where(b => !b.IsDeleted).OrderBy(b => b.BranchTitle).ToListAsync();
            if (department.ClinicBranchId == 0 && branches.Count == 1)
            {
                department.ClinicBranchId = branches[0].ClinicBranchId;
            }
            ViewData["Branches"] = branches;
            return View("Form", department);
        }

        private async Task<IActionResult> Save(Department department)
        {
            await TryUpdateModelAsync(department, "", d => d.DepartmentTitle, d => d.ClinicBranchId);
            // The branch itself is not in the form.
            ModelState.Remove(nameof(department.ClinicBranch));
            if (!await _context.ClinicBranches.AnyAsync(b => b.ClinicBranchId == department.ClinicBranchId && !b.IsDeleted))
            {
                ModelState.AddModelError(nameof(department.ClinicBranchId), "شعبه را انتخاب کنید");
            }
            if (!ModelState.IsValid)
            {
                return await Form(department);
            }
            var userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (department.DepartmentId == 0)
            {
                (department.CreatedAt, department.CreatedBy) = (DateTime.UtcNow, userId);
                _context.Add(department);
            }
            else
            {
                (department.UpdatedAt, department.UpdatedBy) = (DateTime.UtcNow, userId);
            }
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "بخش ذخیره شد";
            return RedirectToAction(nameof(Index));
        }

        // POST: Department/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(long id)
        {
            try
            {
                var department = await _context.Departments.FindAsync(id);
                if (department != null)
                {
                    _context.Departments.Remove(department);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"Department '{department.DepartmentTitle}' has been deleted successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Department not found.";
                }
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "An error occurred while deleting the department.";
                // Log the exception if you have logging configured
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
