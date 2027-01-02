using Microsoft.AspNetCore.Authorization;
using RoyaClinic.Website.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.AdminOnlyPolicy)]
    public class AppointmentStatusController : Controller
    {
        private readonly ClinicDataContext _context;

        public AppointmentStatusController(ClinicDataContext context)
        {
            _context = context;
        }

        // GET: AppointmentStatus
        public async Task<IActionResult> Index()
        {
            var appointmentStatuses = await _context.AppointmentStatuses
                .Include(a => a.Appointments)
                .ToListAsync();
            return View(appointmentStatuses);
        }

        // GET: AppointmentStatus/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var appointmentStatus = await _context.AppointmentStatuses
                .Include(a => a.Appointments)
                    .ThenInclude(apt => apt.Patient)
                .FirstOrDefaultAsync(m => m.AppointmentStatusId == id);
            if (appointmentStatus == null)
            {
                return NotFound();
            }

            return View(appointmentStatus);
        }

        // GET: AppointmentStatus/Create
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public IActionResult Create()
        {
            return View();
        }

        // POST: AppointmentStatus/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Create([Bind("AppointmentStatusId,AppointmentStatusTitle")] DAL.Models.AppointmentStatus appointmentStatus)
        {
            if (ModelState.IsValid)
            {
                _context.Add(appointmentStatus);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"وضعیت نوبت '{appointmentStatus.AppointmentStatusTitle}' با موفقیت ایجاد شد.";
                return RedirectToAction(nameof(Index));
            }
            return View(appointmentStatus);
        }

        // GET: AppointmentStatus/Edit/5
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var appointmentStatus = await _context.AppointmentStatuses.FindAsync(id);
            if (appointmentStatus == null)
            {
                return NotFound();
            }
            return View(appointmentStatus);
        }

        // POST: AppointmentStatus/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Edit(int id, [Bind("AppointmentStatusId,AppointmentStatusTitle")] DAL.Models.AppointmentStatus appointmentStatus)
        {
            if (id != appointmentStatus.AppointmentStatusId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(appointmentStatus);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"وضعیت نوبت '{appointmentStatus.AppointmentStatusTitle}' با موفقیت به‌روزرسانی شد.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!AppointmentStatusExists(appointmentStatus.AppointmentStatusId))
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
            return View(appointmentStatus);
        }

        // POST: AppointmentStatus/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = AuthorizationConstants.SuperAdminOnlyPolicy)]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var appointmentStatus = await _context.AppointmentStatuses
                    .Include(a => a.Appointments)
                    .FirstOrDefaultAsync(a => a.AppointmentStatusId == id);
                if (appointmentStatus != null)
                {
                    if (appointmentStatus.Appointments.Any())
                    {
                        TempData["ErrorMessage"] = $"نمی‌توان وضعیت نوبت '{appointmentStatus.AppointmentStatusTitle}' را حذف کرد زیرا در حال استفاده است.";
                        return RedirectToAction(nameof(Index));
                    }
                    _context.AppointmentStatuses.Remove(appointmentStatus);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"وضعیت نوبت '{appointmentStatus.AppointmentStatusTitle}' با موفقیت حذف شد.";
                }
                else
                {
                    TempData["ErrorMessage"] = "وضعیت نوبت یافت نشد.";
                }
            }
            catch (Exception)
            {
                TempData["ErrorMessage"] = "خطایی در حذف وضعیت نوبت رخ داد.";
            }

            return RedirectToAction(nameof(Index));
        }

        private bool AppointmentStatusExists(int id)
        {
            return _context.AppointmentStatuses.Any(e => e.AppointmentStatusId == id);
        }
    }
}

