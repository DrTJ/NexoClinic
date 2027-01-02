using Microsoft.AspNetCore.Authorization;
using RoyaClinic.Website.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.ClinicStaffPolicy)]
    public class StateController : Controller
    {
        private readonly ClinicDataContext _context;

        public StateController(ClinicDataContext context)
        {
            _context = context;
        }

        // GET: State
        public async Task<IActionResult> Index()
        {
            return View(await _context.States.ToListAsync());
        }

        // GET: State/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var state = await _context.States
                .FirstOrDefaultAsync(m => m.StateId == id);
            if (state == null)
            {
                return NotFound();
            }

            return View(state);
        }

        // GET: State/Create
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public IActionResult Create()
        {
            return View();
        }

        // POST: State/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Create([Bind("StateId,StateName,StateCode,Country,CreatedBy")] State state)
        {
            if (ModelState.IsValid)
            {
                state.CreatedAt = DateTime.UtcNow;
                _context.Add(state);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(state);
        }

        // GET: State/Edit/5
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var state = await _context.States.FindAsync(id);
            if (state == null)
            {
                return NotFound();
            }
            return View(state);
        }

        // POST: State/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Edit(int id, [Bind("StateId,StateName,StateCode,Country,CreatedBy")] State state)
        {
            if (id != state.StateId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    state.UpdatedAt = DateTime.UtcNow;
                    _context.Update(state);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!StateExists(state.StateId))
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
            return View(state);
        }

        // POST: State/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var state = await _context.States.FindAsync(id);
                if (state != null)
                {
                    _context.States.Remove(state);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"State '{state.StateName}' has been deleted successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = "State not found.";
                }
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "An error occurred while deleting the state.";
                // Log the exception if you have logging configured
            }

            return RedirectToAction(nameof(Index));
        }

        private bool StateExists(int id)
        {
            return _context.States.Any(e => e.StateId == id);
        }
    }
}
