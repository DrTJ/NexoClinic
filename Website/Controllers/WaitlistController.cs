using Microsoft.AspNetCore.Authorization;
using RoyaClinic.Website.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;
using System.Security.Claims;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.ClinicStaffPolicy)]
    public class WaitlistController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly AppointmentService _appointmentService;

        public WaitlistController(ClinicDataContext context, AppointmentService appointmentService)
        {
            _context = context;
            _appointmentService = appointmentService;
        }

        // GET: Waitlist
        public async Task<IActionResult> Index(string? statusFilter, int? priorityFilter)
        {
            var waitlist = _context.Waitlists
                .Include(w => w.Patient)
                .Include(w => w.Service)
                .Include(w => w.Employee)
                .AsQueryable();

            // Apply status filter
            if (!string.IsNullOrEmpty(statusFilter))
            {
                waitlist = waitlist.Where(w => w.Status == statusFilter);
            }

            // Apply priority filter
            if (priorityFilter.HasValue)
            {
                waitlist = waitlist.Where(w => w.Priority == priorityFilter.Value);
            }

            // Order by priority (high to low) then by date added
            waitlist = waitlist
                .OrderByDescending(w => w.Priority)
                .ThenBy(w => w.AddedAt);

            return View(await waitlist.ToListAsync());
        }

        // GET: Waitlist/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var waitlist = await _context.Waitlists
                .Include(w => w.Patient)
                .Include(w => w.Service)
                .Include(w => w.Employee)
                .FirstOrDefaultAsync(w => w.WaitlistId == id);

            if (waitlist == null)
            {
                return NotFound();
            }

            return View(waitlist);
        }

        // POST: Waitlist/ProcessWaitlist
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessWaitlist(int maxSlots = 10)
        {
            try
            {
                var createdAppointmentIds = await _appointmentService.ProcessWaitlist(maxSlots);
                TempData["SuccessMessage"] = $"{createdAppointmentIds.Count} appointments created from waitlist.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error processing waitlist: " + ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Waitlist/BookFromWaitlist/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BookFromWaitlist(int id, DateOnly appointmentDate, TimeOnly appointmentTime, int? roomId)
        {
            var waitlistEntry = await _context.Waitlists
                .Include(w => w.Patient)
                .Include(w => w.Service)
                .Include(w => w.Employee)
                .FirstOrDefaultAsync(w => w.WaitlistId == id);

            if (waitlistEntry == null)
            {
                TempData["ErrorMessage"] = "Waitlist entry not found.";
                return RedirectToAction(nameof(Index));
            }

            if (!waitlistEntry.EmployeeId.HasValue)
            {
                TempData["ErrorMessage"] = "Cannot book appointment: no employee specified in waitlist.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var currentUserId = (long)(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0"));

            var appointment = new Appointment
            {
                PatientId = waitlistEntry.PatientId,
                EmployeeId = waitlistEntry.EmployeeId.Value,
                ServiceId = waitlistEntry.ServiceId,
                RoomId = roomId ?? 0,
                StartTime = appointmentDate.ToDateTime(appointmentTime),
                AppointmentStatusId = AppointmentStatus.Scheduled_3,
                ClinicalNotes = $"Booked from waitlist (Priority: {waitlistEntry.Priority})",
                WaitlistId = waitlistEntry.WaitlistId,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = currentUserId
            };

            try
            {
                await _appointmentService.ApplyBookingDetails(appointment);
            }
            catch (ArgumentException ex)
            {
                TempData["ErrorMessage"] = "Cannot book appointment: " + ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }

            // Check for conflicts
            var conflicts = await _appointmentService.DetectConflicts(appointment);
            if (conflicts.Any())
            {
                TempData["ErrorMessage"] = "Cannot book appointment due to conflicts: " + string.Join(", ", conflicts);
                return RedirectToAction(nameof(Details), new { id });
            }

            try
            {
                _context.Appointments.Add(appointment);
                await _context.SaveChangesAsync();

                // Update waitlist entry
                waitlistEntry.Status = "Booked";
                waitlistEntry.BookedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Appointment booked successfully from waitlist.";
                return RedirectToAction("Details", "Appointment", new { id = appointment.AppointmentId });
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error booking appointment: " + ex.Message;
                return RedirectToAction(nameof(Details), new { id });
            }
        }

        // POST: Waitlist/RemoveFromWaitlist/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveFromWaitlist(int id, string reason)
        {
            var waitlistEntry = await _context.Waitlists.FindAsync(id);
            if (waitlistEntry == null)
            {
                TempData["ErrorMessage"] = "Waitlist entry not found.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var currentUserId = (long)(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0"));

                waitlistEntry.Status = "Cancelled";
                waitlistEntry.UpdatedAt = DateTime.UtcNow;
                waitlistEntry.UpdatedBy = currentUserId;

                // Add reason to notes
                if (!string.IsNullOrEmpty(reason))
                {
                    waitlistEntry.Notes = (waitlistEntry.Notes ?? "") + $" [Cancelled: {reason}]";
                }

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Entry removed from waitlist.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error removing from waitlist: " + ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Waitlist/UpdatePriority/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdatePriority(int id, int priority)
        {
            if (priority < 1 || priority > 3)
            {
                TempData["ErrorMessage"] = "Invalid priority level. Must be between 1 and 3.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var waitlistEntry = await _context.Waitlists.FindAsync(id);
            if (waitlistEntry == null)
            {
                TempData["ErrorMessage"] = "Waitlist entry not found.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var currentUserId = (long)(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0"));

                waitlistEntry.Priority = priority;
                waitlistEntry.UpdatedAt = DateTime.UtcNow;
                waitlistEntry.UpdatedBy = currentUserId;

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Priority updated successfully.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error updating priority: " + ex.Message;
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: Waitlist/GetAvailableSlots
        [HttpGet]
        public async Task<IActionResult> GetAvailableSlots(int employeeId, DateOnly date)
        {
            try
            {
                var availableSlots = await _appointmentService.GetAvailableTimeSlots(employeeId, date.ToDateTime(new TimeOnly(0)));
                var availableRooms = await _appointmentService.GetAvailableRooms(date.ToDateTime(new TimeOnly(9, 0))); // Default time for room check

                return Json(new
                {
                    success = true,
                    timeSlots = availableSlots.Select(t => t.ToString("HH:mm")),
                    availableRooms = availableRooms
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: Waitlist/Statistics
        public async Task<IActionResult> Statistics()
        {
            var waits = await _context.Waitlists
                .Where(w => w.Status == "Booked" && w.BookedAt.HasValue)
                .Select(w => new { w.AddedAt, w.BookedAt })
                .ToListAsync();

            var stats = new
            {
                TotalActive = await _context.Waitlists.CountAsync(w => w.Status == "Active"),
                TotalBooked = await _context.Waitlists.CountAsync(w => w.Status == "Booked"),
                TotalExpired = await _context.Waitlists.CountAsync(w => w.Status == "Expired"),
                TotalCancelled = await _context.Waitlists.CountAsync(w => w.Status == "Cancelled"),
                ByPriority = await _context.Waitlists
                    .Where(w => w.Status == "Active")
                    .GroupBy(w => w.Priority)
                    .Select(g => new { Priority = g.Key, Count = g.Count() })
                    .ToListAsync(),
                ByService = await _context.Waitlists
                    .Where(w => w.Status == "Active")
                    .Include(w => w.Service)
                    .GroupBy(w => w.Service.Name)
                    .Select(g => new { Service = g.Key, Count = g.Count() })
                    .ToListAsync(),
                AverageWaitTime = waits.Count == 0 ? 0 : waits.Average(w => (w.BookedAt!.Value - w.AddedAt).TotalDays)
            };

            return View(stats);
        }
    }
}
