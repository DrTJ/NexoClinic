using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Authorization;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.AdminOnlyPolicy)]
    public class ServiceController : Controller
    {
        private readonly ClinicDataContext _context;

        public ServiceController(ClinicDataContext context)
        {
            _context = context;
        }

        // GET: Service
        public async Task<IActionResult> Index()
        {
            var services = await _context.Services
                .Include(s => s.Department)
                .ToListAsync();
            return View(services);
        }

        // GET: Service/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var service = await _context.Services
                .Include(s => s.Department)
                .FirstOrDefaultAsync(m => m.ServiceId == id);
            if (service == null)
            {
                return NotFound();
            }

            return View(service);
        }

        // GET: Service/Create
        public async Task<IActionResult> Create()
        {
            ViewData["DepartmentId"] = await _context.Departments.ToListAsync();
            return View();
        }

        // POST: Service/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,DepartmentId,Name,Description,Price,Duration,Category,IsActive,CreatedBy")] Service service)
        {
            if (ModelState.IsValid)
            {
                service.CreatedAt = DateTime.UtcNow;
                _context.Add(service);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["DepartmentId"] = await _context.Departments.ToListAsync();
            return View(service);
        }

        // GET: Service/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var service = await _context.Services.FindAsync(id);
            if (service == null)
            {
                return NotFound();
            }
            ViewData["DepartmentId"] = await _context.Departments.ToListAsync();
            return View(service);
        }

        // POST: Service/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("Id,DepartmentId,Name,Description,Price,Duration,Category,IsActive,CreatedBy")] Service service)
        {
            if (id != service.ServiceId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    service.UpdatedAt = DateTime.UtcNow;
                    _context.Update(service);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ServiceExists(service.ServiceId))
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
            ViewData["DepartmentId"] = await _context.Departments.ToListAsync();
            return View(service);
        }

        // POST: Service/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(long id)
        {
            try
            {
                var service = await _context.Services.FindAsync(id);
                if (service != null)
                {
                    _context.Services.Remove(service);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"Service '{service.Name}' has been deleted successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Service not found.";
                }
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "An error occurred while deleting the service.";
                // Log the exception if you have logging configured
            }

            return RedirectToAction(nameof(Index));
        }

        private bool ServiceExists(long id)
        {
            return _context.Services.Any(e => e.ServiceId == id);
        }
    }
}
