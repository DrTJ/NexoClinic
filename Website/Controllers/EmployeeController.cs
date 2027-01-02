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
        public async Task<IActionResult> Create()
        {
            ViewData["MainPositionId"] = await _context.Positions.ToListAsync();
            return View();
        }

        // POST: Employee/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,ClinicId,ClinicBranchId,DepartmentId,FirstName,LastName,Email,Phone,MainPositionId,Specialization,LicenseNumber,Experience,Education,Availability,ConsultationFee,IsActive,HireDate,Address,EmergencyContact,EmergencyPhone,CreatedBy")] Employee employee, int? currencyId)
        {
            employee.ConsultationFee = _money.ToStored(employee.ConsultationFee, currencyId: currencyId);
            if (ModelState.IsValid)
            {
                employee.CreatedAt = DateTime.UtcNow;
                _context.Add(employee);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["MainPositionId"] = await _context.Positions.ToListAsync();
            return View(employee);
        }

        // GET: Employee/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var employee = await _context.Employees.FindAsync(id);
            if (employee == null)
            {
                return NotFound();
            }
            ViewData["MainPositionId"] = await _context.Positions.ToListAsync();
            return View(employee);
        }

        // POST: Employee/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("Id,ClinicId,ClinicBranchId,DepartmentId,FirstName,LastName,Email,Phone,MainPositionId,Specialization,LicenseNumber,Experience,Education,Availability,ConsultationFee,IsActive,HireDate,Address,EmergencyContact,EmergencyPhone,CreatedBy")] Employee employee, int? currencyId)
        {
            var storedFee = await _context.Employees
                .Where(e => e.EmployeeId == id)
                .Select(e => (decimal?)e.ConsultationFee)
                .FirstOrDefaultAsync();
            employee.ConsultationFee = _money.ToStored(employee.ConsultationFee, storedFee, currencyId);

            if (id != employee.EmployeeId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    employee.UpdatedAt = DateTime.UtcNow;
                    _context.Update(employee);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!EmployeeExists(employee.EmployeeId))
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
            ViewData["MainPositionId"] = await _context.Positions.ToListAsync();
            return View(employee);
        }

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

        private bool EmployeeExists(long id)
        {
            return _context.Employees.Any(e => e.EmployeeId == id);
        }
    }
}
