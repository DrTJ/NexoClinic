using Microsoft.AspNetCore.Authorization;
using RoyaClinic.Website.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.ClinicStaffPolicy)]
    public class RoomController : Controller
    {
        private readonly ClinicDataContext _context;

        public RoomController(ClinicDataContext context)
        {
            _context = context;
        }

        // GET: Room
        public async Task<IActionResult> Index()
        {
            var rooms = await _context.Rooms
                .Include(r => r.Services)
                .ToListAsync();
            // Load related data for display
            var departmentIds = rooms.Select(r => r.DepartmentId).Distinct();
            var roomTypeIds = rooms.Select(r => r.RoomTypeId).Distinct();
            ViewBag.Departments = await _context.Departments
                .Where(d => departmentIds.Contains(d.DepartmentId))
                .ToDictionaryAsync(d => d.DepartmentId, d => d.DepartmentTitle);
            ViewBag.RoomTypes = await _context.RoomTypes
                .Where(rt => roomTypeIds.Contains(rt.RoomTypeId))
                .ToDictionaryAsync(rt => rt.RoomTypeId, rt => rt.RoomTypeTitle);
            return View(rooms);
        }

        // GET: Room/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var room = await _context.Rooms
                .Include(r => r.Services)
                .FirstOrDefaultAsync(m => m.RoomId == id);
            if (room == null)
            {
                return NotFound();
            }

            // Load related data
            ViewBag.Department = await _context.Departments.FirstOrDefaultAsync(d => d.DepartmentId == room.DepartmentId);
            ViewBag.RoomType = await _context.RoomTypes.FirstOrDefaultAsync(rt => rt.RoomTypeId == room.RoomTypeId);

            return View(room);
        }

        // GET: Room/Create
        public async Task<IActionResult> Create()
        {
            ViewData["Departments"] = await _context.Departments.ToListAsync();
            ViewData["RoomTypes"] = await _context.RoomTypes.ToListAsync();
            ViewData["Services"] = await _context.Services.ToListAsync();
            return View();
        }

        // POST: Room/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("DepartmentId,RoomCode,RoomTitle,RoomTypeId,Address")] Room room, long[] selectedServices)
        {
            if (ModelState.IsValid)
            {
                room.CreatedAt = DateTime.UtcNow;
                room.CreatedBy = 1; // Placeholder for CreatedBy
                room.IsActive = true;
                room.ResponsibleEmployeeId = 1; // Placeholder for ResponsibleEmployeeId
                room.DefaultServiceId = selectedServices.Length > 0 ? selectedServices[0] : 1; // Placeholder for DefaultServiceId

                _context.Add(room);
                await _context.SaveChangesAsync();

                // Add selected services
                if (selectedServices != null && selectedServices.Length > 0)
                {
                    var services = await _context.Services.Where(s => selectedServices.Contains(s.ServiceId)).ToListAsync();
                    room.Services = services;
                    await _context.SaveChangesAsync();
                }

                TempData["SuccessMessage"] = $"Room '{room.RoomTitle}' has been created successfully.";
                return RedirectToAction(nameof(Index));
            }
            ViewData["Departments"] = await _context.Departments.ToListAsync();
            ViewData["RoomTypes"] = await _context.RoomTypes.ToListAsync();
            ViewData["Services"] = await _context.Services.ToListAsync();
            return View(room);
        }

        // GET: Room/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var room = await _context.Rooms
                .Include(r => r.Services)
                .FirstOrDefaultAsync(r => r.RoomId == id);
            if (room == null)
            {
                return NotFound();
            }
            ViewData["Departments"] = await _context.Departments.ToListAsync();
            ViewData["RoomTypes"] = await _context.RoomTypes.ToListAsync();
            ViewData["Services"] = await _context.Services.ToListAsync();
            ViewData["SelectedServices"] = room.Services.Select(s => s.ServiceId).ToList();
            return View(room);
        }

        // POST: Room/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("RoomId,DepartmentId,RoomCode,RoomTitle,RoomTypeId,Address")] Room room, long[] selectedServices)
        {
            if (id != room.RoomId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    // Get the existing room with services
                    var existingRoom = await _context.Rooms
                        .Include(r => r.Services)
                        .FirstOrDefaultAsync(r => r.RoomId == id);

                    if (existingRoom == null)
                    {
                        return NotFound();
                    }

                    // Update room properties
                    existingRoom.DepartmentId = room.DepartmentId;
                    existingRoom.RoomCode = room.RoomCode;
                    existingRoom.RoomTitle = room.RoomTitle;
                    existingRoom.RoomTypeId = room.RoomTypeId;
                    existingRoom.Address = room.Address;

                    // Update services
                    existingRoom.Services.Clear();
                    if (selectedServices != null && selectedServices.Length > 0)
                    {
                        var services = await _context.Services.Where(s => selectedServices.Contains(s.ServiceId)).ToListAsync();
                        foreach (var service in services)
                        {
                            existingRoom.Services.Add(service);
                        }
                    }

                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"Room '{room.RoomTitle}' has been updated successfully.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!RoomExists(room.RoomId))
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
            ViewData["Departments"] = await _context.Departments.ToListAsync();
            ViewData["RoomTypes"] = await _context.RoomTypes.ToListAsync();
            ViewData["Services"] = await _context.Services.ToListAsync();
            return View(room);
        }

        // POST: Room/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(long id)
        {
            try
            {
                var room = await _context.Rooms.FindAsync(id);
                if (room != null)
                {
                    _context.Rooms.Remove(room);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"Room '{room.RoomTitle}' has been deleted successfully.";
                }
                else
                {
                    TempData["ErrorMessage"] = "Room not found.";
                }
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "An error occurred while deleting the room. It may be referenced by other records.";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool RoomExists(long id)
        {
            return _context.Rooms.Any(e => e.RoomId == id);
        }
    }
}

