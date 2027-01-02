using Microsoft.AspNetCore.Authorization;
using RoyaClinic.Website.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Controllers
{
	[Authorize(Policy = AuthorizationConstants.ClinicStaffPolicy)]
	public class AvailabilityPatternController : Controller
	{
		private readonly ClinicDataContext _context;

		public AvailabilityPatternController(ClinicDataContext context)
		{
			_context = context;
		}

		// GET: AvailabilityPattern
		public async Task<IActionResult> Index()
		{
			var items = await _context.AvailabilityPatterns
				.OrderBy(a => a.DayOfWeek)
				.ThenBy(a => a.StartTime)
				.ToListAsync();
			return View(items);
		}

		// GET: AvailabilityPattern/Details/5
		public async Task<IActionResult> Details(long? id)
		{
			if (id == null)
			{
				return NotFound();
			}

			var item = await _context.AvailabilityPatterns
				.FirstOrDefaultAsync(m => m.AvailabilityPatternId == id);
			if (item == null)
			{
				return NotFound();
			}

			return View(item);
		}

		// GET: AvailabilityPattern/Create
		public IActionResult Create()
		{
			return View();
		}

		// POST: AvailabilityPattern/Create
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Create([Bind("DayOfWeek,StartTime,EndTime,StartDate,EndDate,IsActive,CreatedBy")] AvailabilityPattern availabilityPattern)
		{
			if (ModelState.IsValid)
			{
				var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
				var author = await _context.Employees.Where(e => !e.IsDeleted)
					.OrderByDescending(e => e.Email == email).ThenBy(e => e.EmployeeId).FirstOrDefaultAsync();
				if (author == null)
				{
					ModelState.AddModelError("", "ابتدا یک کارمند ثبت کنید");
					return View(availabilityPattern);
				}
				availabilityPattern.CreatedBy = author.EmployeeId;
				availabilityPattern.CreatedAt = DateTime.UtcNow;
				_context.Add(availabilityPattern);
				await _context.SaveChangesAsync();
				return RedirectToAction(nameof(Index));
			}
			return View(availabilityPattern);
		}

		// GET: AvailabilityPattern/Edit/5
		public async Task<IActionResult> Edit(long? id)
		{
			if (id == null)
			{
				return NotFound();
			}

			var availabilityPattern = await _context.AvailabilityPatterns.FindAsync(id);
			if (availabilityPattern == null)
			{
				return NotFound();
			}
			return View(availabilityPattern);
		}

		// POST: AvailabilityPattern/Edit/5
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Edit(long id, [Bind("AvailabilityPatternId,DayOfWeek,StartTime,EndTime,StartDate,EndDate,IsActive,CreatedBy,CreatedAt")] AvailabilityPattern availabilityPattern)
		{
			if (id != availabilityPattern.AvailabilityPatternId)
			{
				return NotFound();
			}

			if (ModelState.IsValid)
			{
				try
				{
					var existing = await _context.AvailabilityPatterns
						.FirstOrDefaultAsync(a => a.AvailabilityPatternId == id);
					if (existing == null)
					{
						return NotFound();
					}

					// Copy allowed UI fields
					existing.DayOfWeek = availabilityPattern.DayOfWeek;
					existing.StartTime = availabilityPattern.StartTime;
					existing.EndTime = availabilityPattern.EndTime;
					existing.StartDate = availabilityPattern.StartDate;
					existing.EndDate = availabilityPattern.EndDate;
					existing.IsActive = availabilityPattern.IsActive;
					existing.UpdatedAt = DateTime.UtcNow;

					await _context.SaveChangesAsync();
				}
				catch (DbUpdateConcurrencyException)
				{
					if (!AvailabilityPatternExists(availabilityPattern.AvailabilityPatternId))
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
			return View(availabilityPattern);
		}

		// POST: AvailabilityPattern/Delete/5
		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Delete(long id)
		{
			try
			{
				var availabilityPattern = await _context.AvailabilityPatterns.FindAsync(id);
				if (availabilityPattern != null)
				{
					_context.AvailabilityPatterns.Remove(availabilityPattern);
					await _context.SaveChangesAsync();
					TempData["SuccessMessage"] = "الگوی دسترسی با موفقیت حذف شد.";
				}
				else
				{
					TempData["ErrorMessage"] = "الگوی دسترسی یافت نشد.";
				}
			}
			catch (Exception)
			{
				TempData["ErrorMessage"] = "خطا هنگام حذف الگوی دسترسی رخ داد.";
			}

			return RedirectToAction(nameof(Index));
		}

		private bool AvailabilityPatternExists(long id)
		{
			return _context.AvailabilityPatterns.Any(e => e.AvailabilityPatternId == id);
		}
	}
}

