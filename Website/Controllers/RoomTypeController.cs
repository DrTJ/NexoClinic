using Microsoft.AspNetCore.Authorization;
using RoyaClinic.Website.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.ClinicStaffPolicy)]
    public class RoomTypeController : Controller
    {
        private readonly ClinicDataContext _context;

        public RoomTypeController(ClinicDataContext context)
        {
            _context = context;
        }

        // GET: RoomType
        public async Task<IActionResult> Index()
        {
            var roomTypes = await _context.RoomTypes.ToListAsync();
            // Get room counts per room type
            var roomCounts = await _context.Rooms
                .GroupBy(r => r.RoomTypeId)
                .Select(g => new { RoomTypeId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.RoomTypeId, x => x.Count);
            ViewBag.RoomCounts = roomCounts;
            return View(roomTypes);
        }

        // GET: RoomType/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var roomType = await _context.RoomTypes
                .FirstOrDefaultAsync(m => m.RoomTypeId == id);
            if (roomType == null)
            {
                return NotFound();
            }

            // Get rooms for this room type with department info
            var rooms = await _context.Rooms
                .Where(r => r.RoomTypeId == id)
                .ToListAsync();
            var departmentIds = rooms.Select(r => r.DepartmentId).Distinct();
            var departments = await _context.Departments
                .Where(d => departmentIds.Contains(d.DepartmentId))
                .ToDictionaryAsync(d => d.DepartmentId, d => d.DepartmentTitle);
            ViewBag.Rooms = rooms;
            ViewBag.Departments = departments;

            return View(roomType);
        }

        // GET: RoomType/Create
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public IActionResult Create()
        {
            return View();
        }

        // POST: RoomType/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Create([Bind("RoomTypeId,RoomTypeTitle")] DAL.Models.RoomType roomType)
        {
            if (ModelState.IsValid)
            {
                _context.Add(roomType);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"نوع اتاق '{roomType.RoomTypeTitle}' با موفقیت ایجاد شد.";
                return RedirectToAction(nameof(Index));
            }
            return View(roomType);
        }

        // GET: RoomType/Edit/5
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var roomType = await _context.RoomTypes.FindAsync(id);
            if (roomType == null)
            {
                return NotFound();
            }
            return View(roomType);
        }

        // POST: RoomType/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Edit(int id, [Bind("RoomTypeId,RoomTypeTitle")] DAL.Models.RoomType roomType)
        {
            if (id != roomType.RoomTypeId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(roomType);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"نوع اتاق '{roomType.RoomTypeTitle}' با موفقیت به‌روزرسانی شد.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!RoomTypeExists(roomType.RoomTypeId))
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
            return View(roomType);
        }

        // POST: RoomType/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var roomType = await _context.RoomTypes
                    .FirstOrDefaultAsync(r => r.RoomTypeId == id);
                if (roomType != null)
                {
                    // Check if any rooms are using this room type
                    var hasRooms = await _context.Rooms.AnyAsync(r => r.RoomTypeId == id);
                    if (hasRooms)
                    {
                        TempData["ErrorMessage"] = $"نمی‌توان نوع اتاق '{roomType.RoomTypeTitle}' را حذف کرد زیرا در حال استفاده است.";
                        return RedirectToAction(nameof(Index));
                    }
                    _context.RoomTypes.Remove(roomType);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"نوع اتاق '{roomType.RoomTypeTitle}' با موفقیت حذف شد.";
                }
                else
                {
                    TempData["ErrorMessage"] = "نوع اتاق یافت نشد.";
                }
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "خطایی در حذف نوع اتاق رخ داد.";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool RoomTypeExists(int id)
        {
            return _context.RoomTypes.Any(e => e.RoomTypeId == id);
        }
    }
}

