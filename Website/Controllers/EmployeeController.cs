using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Authorization;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.AdminOnlyPolicy)]
    public class EmployeeController : Controller
    {
        private readonly ClinicDataContext _context;

        private readonly MoneyService _money;

        public EmployeeController(ClinicDataContext context, MoneyService money)
        {
            _money = money;
            _context = context;
        }

        // GET: Employee
        public async Task<IActionResult> Index()
        {
            var employees = await _context.Employees
                // .Include(e => e.MainPosition)
                .ToListAsync();
            return View(employees);
        }

        // GET: Employee/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var employee = await _context.Employees
                // .Include(e => e.MainPosition)
                .FirstOrDefaultAsync(m => m.EmployeeId == id);
            if (employee == null)
            {
                return NotFound();
            }

            return View(employee);
        }

        // GET: Employee/Create
        public async Task<IActionResult> Create() => await Form(new Employee { IsActive = true });

        // POST: Employee/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName(nameof(Create))]
        public async Task<IActionResult> CreatePost(int? currencyId) => await Save(new Employee(), currencyId);

        // GET: Employee/Edit/5
        public async Task<IActionResult> Edit(long id) => await Find(id) is { } employee ? await Form(employee) : NotFound();

        // POST: Employee/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName(nameof(Edit))]
        public async Task<IActionResult> EditPost(long id, int? currencyId) => await Find(id) is { } employee ? await Save(employee, currencyId) : NotFound();

        private Task<Employee?> Find(long id) => _context.Employees.FirstOrDefaultAsync(e => e.EmployeeId == id);

        private async Task<IActionResult> Form(Employee employee)
        {
            ViewData["Positions"] = await _context.Positions.OrderBy(p => p.PositionTitle).ToListAsync();
            var branches = await _context.ClinicBranches.Where(b => !b.IsDeleted).OrderBy(b => b.BranchTitle).ToListAsync();
            if (employee.ClinicBranchId == 0 && branches.Count == 1)
            {
                employee.ClinicBranchId = branches[0].ClinicBranchId;
            }
            ViewData["Branches"] = branches;
            ViewData["Departments"] = await _context.Departments.OrderBy(d => d.DepartmentTitle).ToListAsync();
            return View("Form", employee);
        }

        private async Task<IActionResult> Save(Employee employee, int? currencyId)
        {
            var isNew = employee.EmployeeId == 0;
            var storedFee = employee.ConsultationFee;
            // Only these fields come from the form, so nothing else can be changed or cleared by it.
            await TryUpdateModelAsync(employee, "", e => e.FirstName, e => e.LastName, e => e.Email, e => e.Phone, e => e.Specialization, e => e.LicenseNumber,
                e => e.Experience, e => e.ConsultationFee, e => e.Education, e => e.Availability, e => e.HireDate, e => e.MainPositionId, e => e.ClinicBranchId,
                e => e.DepartmentId, e => e.Address, e => e.EmergencyContact, e => e.EmergencyPhone, e => e.IsActive);
            if (!await _context.ClinicBranches.AnyAsync(b => b.ClinicBranchId == employee.ClinicBranchId && !b.IsDeleted))
            {
                ModelState.AddModelError(nameof(employee.ClinicBranchId), "شعبه را انتخاب کنید");
            }
            if (employee.DepartmentId != null && !await _context.Departments.AnyAsync(d => d.DepartmentId == employee.DepartmentId))
            {
                ModelState.AddModelError(nameof(employee.DepartmentId), "این بخش وجود ندارد");
            }
            if (employee.MainPositionId != null && !await _context.Positions.AnyAsync(p => p.Id == employee.MainPositionId))
            {
                ModelState.AddModelError(nameof(employee.MainPositionId), "این سمت وجود ندارد");
            }
            if (await _context.Employees.AnyAsync(e => e.EmployeeId != employee.EmployeeId && e.Email == employee.Email))
            {
                ModelState.AddModelError(nameof(employee.Email), "کارمند دیگری این ایمیل را دارد");
            }
            if (await _context.Employees.AnyAsync(e => e.EmployeeId != employee.EmployeeId && e.LicenseNumber == employee.LicenseNumber))
            {
                ModelState.AddModelError(nameof(employee.LicenseNumber), "کارمند دیگری این شماره مجوز را دارد");
            }
            employee.ConsultationFee = _money.ToStored(employee.ConsultationFee, isNew ? null : storedFee, currencyId);
            if (!ModelState.IsValid)
            {
                return await Form(employee);
            }
            if (isNew)
            {
                (employee.CreatedAt, employee.CreatedBy) = (DateTime.UtcNow, UserId);
                _context.Add(employee);
            }
            else
            {
                (employee.UpdatedAt, employee.UpdatedBy) = (DateTime.UtcNow, UserId);
            }
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "اطلاعات کارمند ذخیره شد";
            return RedirectToAction(nameof(Index));
        }

        private long UserId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // POST: Employee/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(long id)
        {
            try
            {
                var employee = await _context.Employees.FindAsync(id);
                if (employee != null)
                {
                    _context.Employees.Remove(employee);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"Employee '{employee.FirstName} {employee.LastName}' has been deleted successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Employee not found.";
                }
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "An error occurred while deleting the employee.";
                // Log the exception if you have logging configured
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
