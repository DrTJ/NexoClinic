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
    public class ServiceController : Controller
    {
        private readonly ClinicDataContext _context;

        private readonly MoneyService _money;

        private readonly SubscriptionService _subscriptions;

        public ServiceController(ClinicDataContext context, MoneyService money, SubscriptionService subscriptions)
        {
            _subscriptions = subscriptions;
            _money = money;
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
        public async Task<IActionResult> Create([Bind("DepartmentId,Name,Description,Price,Duration,Category,IsActive")] Service service, int? currencyId)
        {
            service.Price = _money.ToStored(service.Price, currencyId: currencyId);
            if (service.IsActive && await _subscriptions.RefuseService() is string full)
            {
                ModelState.AddModelError("", full);
            }
            if (ModelState.IsValid)
            {
                service.CreatedAt = DateTime.UtcNow;
                service.CreatedBy = GetCurrentUserId();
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
        public async Task<IActionResult> Edit(long id, [Bind("ServiceId,DepartmentId,Name,Description,Price,Duration,Category,IsActive")] Service form, int? currencyId)
        {
            var service = await _context.Services.FindAsync(id);
            if (id != form.ServiceId || service == null)
            {
                return NotFound();
            }

            if (form.IsActive && !service.IsActive && await _subscriptions.RefuseService() is string full)
            {
                ModelState.AddModelError("", full);
            }

            // Copy only what the form edits; everything else on the record is kept.
            service.DepartmentId = form.DepartmentId;
            service.Name = form.Name;
            service.Description = form.Description;
            service.Price = _money.ToStored(form.Price, service.Price, currencyId);
            service.Duration = form.Duration;
            service.Category = form.Category;
            service.IsActive = form.IsActive;

            if (ModelState.IsValid)
            {
                service.UpdatedAt = DateTime.UtcNow;
                service.UpdatedBy = GetCurrentUserId();
                await _context.SaveChangesAsync();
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

        private long GetCurrentUserId() =>
            long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new InvalidOperationException("The signed-in user has no ID."));
    }
}
