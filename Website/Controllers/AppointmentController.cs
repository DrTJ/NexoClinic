using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Models;

namespace RoyaClinic.Website.Controllers
{
    public class AppointmentController : Controller
    {
        private readonly ClinicDataContext _context;

        public AppointmentController(ClinicDataContext context)
        {
            _context = context;
        }

        // GET: Appointment
        public async Task<IActionResult> Index(string? searchString, string? statusFilter, DateTime? dateFilter)
        {
            var appointments = _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Employee)
                .Include(a => a.Service)
                .AsQueryable();

            // Apply search filter
            if (!string.IsNullOrEmpty(searchString))
            {
                appointments = appointments.Where(a => 
                    a.Patient.FirstName.Contains(searchString) ||
                    a.Patient.LastName.Contains(searchString) ||
                    a.Employee.FirstName.Contains(searchString) ||
                    a.Employee.LastName.Contains(searchString) ||
                    a.Service.Name.Contains(searchString));
            }

            // Apply status filter
            if (!string.IsNullOrEmpty(statusFilter))
            {
                appointments = appointments.Where(a => a.Status == statusFilter);
            }

            // Apply date filter
            if (dateFilter.HasValue)
            {
                appointments = appointments.Where(a => a.AppointmentDate == DateOnly.FromDateTime(dateFilter.Value));
            }

            // Order by date and time
            appointments = appointments.OrderBy(a => a.AppointmentDate).ThenBy(a => a.AppointmentTime);

            ViewBag.SearchString = searchString;
            ViewBag.StatusFilter = statusFilter;
            ViewBag.DateFilter = dateFilter?.ToString("yyyy-MM-dd");
            ViewBag.StatusOptions = new List<string> { "Pending", "Confirmed", "Completed", "Cancelled", "No-Show" };

            return View(await appointments.ToListAsync());
        }

        // GET: Appointment/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var appointment = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Employee)
                .Include(a => a.Service)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (appointment == null)
            {
                return NotFound();
            }

            return View(appointment);
        }

        // GET: Appointment/Create
        public IActionResult Create()
        {
            ViewBag.Patients = _context.Patients
                .OrderBy(p => p.FirstName)
                .ThenBy(p => p.LastName)
                .Select(p => new { Value = p.Id, Text = $"{p.FirstName} {p.LastName}" })
                .ToList();

            ViewBag.Employees = _context.Employees
                .Where(e => e.IsActive)
                .OrderBy(e => e.FirstName)
                .ThenBy(e => e.LastName)
                .Select(e => new { Value = e.Id, Text = $"{e.FirstName} {e.LastName} - {e.Specialization}" })
                .ToList();

            ViewBag.Services = _context.Services
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new { Value = s.Id, Text = s.Name })
                .ToList();

            ViewBag.StatusOptions = new List<string> { "Pending", "Confirmed", "Completed", "Cancelled", "No-Show" };

            return View();
        }

        // POST: Appointment/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("PatientId,EmployeeId,ServiceId,AppointmentDate,AppointmentTime,Status,Notes,CreatedBy")] Appointment appointment)
        {
            if (ModelState.IsValid)
            {
                appointment.CreatedAt = DateTime.UtcNow;
                _context.Add(appointment);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "نوبت با موفقیت ثبت شد.";
                return RedirectToAction(nameof(Index));
            }

            // Reload dropdown data if model is invalid
            ViewBag.Patients = _context.Patients
                .OrderBy(p => p.FirstName)
                .ThenBy(p => p.LastName)
                .Select(p => new { Value = p.Id, Text = $"{p.FirstName} {p.LastName}" })
                .ToList();

            ViewBag.Employees = _context.Employees
                .Where(e => e.IsActive)
                .OrderBy(e => e.FirstName)
                .ThenBy(e => e.LastName)
                .Select(e => new { Value = e.Id, Text = $"{e.FirstName} {e.LastName} - {e.Specialization}" })
                .ToList();

            ViewBag.Services = _context.Services
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new { Value = s.Id, Text = s.Name })
                .ToList();

            ViewBag.StatusOptions = new List<string> { "Pending", "Confirmed", "Completed", "Cancelled", "No-Show" };

            return View(appointment);
        }

        // GET: Appointment/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null)
            {
                return NotFound();
            }

            ViewBag.Patients = _context.Patients
                .OrderBy(p => p.FirstName)
                .ThenBy(p => p.LastName)
                .Select(p => new { Value = p.Id, Text = $"{p.FirstName} {p.LastName}" })
                .ToList();

            ViewBag.Employees = _context.Employees
                .Where(e => e.IsActive)
                .OrderBy(e => e.FirstName)
                .ThenBy(e => e.LastName)
                .Select(e => new { Value = e.Id, Text = $"{e.FirstName} {e.LastName} - {e.Specialization}" })
                .ToList();

            ViewBag.Services = _context.Services
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new { Value = s.Id, Text = s.Name })
                .ToList();

            ViewBag.StatusOptions = new List<string> { "Pending", "Confirmed", "Completed", "Cancelled", "No-Show" };

            return View(appointment);
        }

        // POST: Appointment/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,PatientId,EmployeeId,ServiceId,AppointmentDate,AppointmentTime,Status,Notes,CreatedAt,CreatedBy,UpdatedBy")] Appointment appointment)
        {
            if (id != appointment.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    appointment.UpdatedAt = DateTime.UtcNow;
                    _context.Update(appointment);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "نوبت با موفقیت به‌روزرسانی شد.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!AppointmentExists(appointment.Id))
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

            // Reload dropdown data if model is invalid
            ViewBag.Patients = _context.Patients
                .OrderBy(p => p.FirstName)
                .ThenBy(p => p.LastName)
                .Select(p => new { Value = p.Id, Text = $"{p.FirstName} {p.LastName}" })
                .ToList();

            ViewBag.Employees = _context.Employees
                .Where(e => e.IsActive)
                .OrderBy(e => e.FirstName)
                .ThenBy(e => e.LastName)
                .Select(e => new { Value = e.Id, Text = $"{e.FirstName} {e.LastName} - {e.Specialization}" })
                .ToList();

            ViewBag.Services = _context.Services
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new { Value = s.Id, Text = s.Name })
                .ToList();

            ViewBag.StatusOptions = new List<string> { "Pending", "Confirmed", "Completed", "Cancelled", "No-Show" };

            return View(appointment);
        }

        // GET: Appointment/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var appointment = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Employee)
                .Include(a => a.Service)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (appointment == null)
            {
                return NotFound();
            }

            return View(appointment);
        }

        // POST: Appointment/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment != null)
            {
                _context.Appointments.Remove(appointment);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "نوبت با موفقیت حذف شد.";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Appointment/Cancel/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment != null)
            {
                appointment.Status = "Cancelled";
                appointment.UpdatedAt = DateTime.UtcNow;
                _context.Update(appointment);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "نوبت با موفقیت لغو شد.";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Appointment/Complete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id)
        {
            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment != null)
            {
                appointment.Status = "Completed";
                appointment.UpdatedAt = DateTime.UtcNow;
                _context.Update(appointment);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "نوبت با موفقیت تکمیل شد.";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool AppointmentExists(int id)
        {
            return _context.Appointments.Any(e => e.Id == id);
        }
    }
}
