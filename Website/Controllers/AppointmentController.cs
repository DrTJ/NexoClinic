using Microsoft.AspNetCore.Authorization;
using RoyaClinic.Website.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Helpers;
using RoyaClinic.Website.Models;
using RoyaClinic.Website.Services;
using System.Security.Claims;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.ClinicStaffPolicy)]
    public class AppointmentController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly WorkflowService _workflowService;
        private readonly AppointmentService _appointmentService;
        private readonly ExportService _exportService;
        private readonly ClinicBranchService _clinicBranchService;
        private readonly NotificationService _notifications;

        public AppointmentController(ClinicDataContext context, WorkflowService workflowService, AppointmentService appointmentService, ExportService exportService, ClinicBranchService clinicBranchService, NotificationService notifications)
        {
            _notifications = notifications;
            _context = context;
            _workflowService = workflowService;
            _appointmentService = appointmentService;
            _exportService = exportService;
            _clinicBranchService = clinicBranchService;
        }

        // GET: Appointment
        public async Task<IActionResult> Index(string? searchString, string? statusFilter, DateTime? dateFilter)
        {
            var appointments = _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Employee)
                .Include(a => a.Service)
                .Include(a => a.AppointmentStatus)
                .AsQueryable();

            // Apply clinic branch filtering
            appointments = _clinicBranchService.ApplyClinicBranchFilter(appointments);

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
                appointments = appointments.Where(a => a.AppointmentStatus.AppointmentStatusTitle == statusFilter || a.AppointmentStatus.AppointmentStatusTitle_En == statusFilter);
            }

            // Apply date filter
            if (dateFilter.HasValue)
            {
                var startDateTime = dateFilter.Value.Date;
                var endDateTime = startDateTime.AddDays(1);
                appointments = appointments.Where(a => a.StartTime >= startDateTime && a.StartTime < endDateTime);
            }

            // Order by date and time
            appointments = appointments.OrderBy(a => a.StartTime);

            ViewBag.SearchString = searchString;
            ViewBag.StatusFilter = statusFilter;
            ViewBag.DateFilter = dateFilter?.ToString("yyyy-MM-dd");
            ViewBag.StatusOptions = await _context.AppointmentStatuses.OrderBy(s => s.AppointmentStatusId).Select(s => s.AppointmentStatusTitle).ToListAsync();

            return View(await appointments.ToListAsync());
        }

        // GET: Appointment/Export
        public async Task<IActionResult> Export(string format = "excel", DateTime? startDate = null, DateTime? endDate = null, string? statusFilter = null)
        {
            try
            {
                var fileName = $"appointments_{DateTime.Now:yyyyMMdd_HHmmss}";
                byte[] fileBytes;

                switch (format.ToLower())
                {
                    case "excel":
                        fileBytes = await _exportService.ExportAppointmentsToExcel(startDate, endDate);
                        fileName += ".xlsx";
                        return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);

                    case "csv":
                        var appointmentsQuery = _context.Appointments
                            .Include(a => a.Patient)
                            .Include(a => a.Service)
                            .Include(a => a.Employee)
                            .Include(a => a.AppointmentStatus)
                            .Include(a => a.Room)
                            .AsQueryable();

                        if (startDate.HasValue)
                            appointmentsQuery = appointmentsQuery.Where(a => a.StartTime.Date >= startDate.Value.Date);
                        if (endDate.HasValue)
                            appointmentsQuery = appointmentsQuery.Where(a => a.StartTime.Date <= endDate.Value.Date);
                        if (!string.IsNullOrEmpty(statusFilter))
                            appointmentsQuery = appointmentsQuery.Where(a => a.AppointmentStatus.AppointmentStatusTitle == statusFilter || a.AppointmentStatus.AppointmentStatusTitle_En == statusFilter);
                        var headers = new[] { "ID", "Patient", "Service", "Practitioner", "Start Time", "End Time", "Status", "Room", "Notes", "Created Date" };
                        fileBytes = await _exportService.ExportToCsv(appointmentsQuery, headers, a =>
                            new object[] {
                                a.AppointmentId,
                                $"{a.Patient.FirstName} {a.Patient.LastName}",
                                a.Service.Name,
                                $"{a.Employee.FirstName} {a.Employee.LastName}",
                                a.StartTime.ToString("yyyy-MM-dd HH:mm"),
                                a.EndTime.ToString("yyyy-MM-dd HH:mm"),
                                a.AppointmentStatus.AppointmentStatusTitle,
                                a.Room?.RoomTitle ?? "",
                                a.PatientNotes ?? "",
                                a.ClinicalNotes ?? "",
                                a.TreatmentNotes ?? "",
                                a.CreatedAt.ToString("yyyy-MM-dd HH:mm")
                            });
                        fileName += ".csv";
                        return File(fileBytes, "text/csv", fileName);

                    case "pdf":
                        appointmentsQuery = _context.Appointments
                            .Include(a => a.Patient)
                            .Include(a => a.Service)
                            .Include(a => a.Employee)
                            .Include(a => a.AppointmentStatus);

                        if (startDate.HasValue)
                            appointmentsQuery = appointmentsQuery.Where(a => a.StartTime.Date >= startDate.Value.Date);
                        if (endDate.HasValue)
                            appointmentsQuery = appointmentsQuery.Where(a => a.StartTime.Date <= endDate.Value.Date);
                        if (!string.IsNullOrEmpty(statusFilter))
                            appointmentsQuery = appointmentsQuery.Where(a => a.AppointmentStatus.AppointmentStatusTitle == statusFilter || a.AppointmentStatus.AppointmentStatusTitle_En == statusFilter);

                        headers = new[] { "ID", "Patient", "Service", "Practitioner", "Date/Time", "Status", "Created" };
                        fileBytes = await _exportService.ExportToPdf(appointmentsQuery, "Appointment List", headers, a =>
                            new object[] {
                                a.AppointmentId,
                                $"{a.Patient.FirstName} {a.Patient.LastName}",
                                a.Service.Name,
                                $"{a.Employee.FirstName} {a.Employee.LastName}",
                                a.StartTime.ToString("yyyy-MM-dd HH:mm"),
                                a.AppointmentStatus.AppointmentStatusTitle,
                                a.AppointmentStatus.AppointmentStatusTitle_En,
                                a.CreatedAt.ToString("yyyy-MM-dd")
                            });
                        fileName += ".pdf";
                        return File(fileBytes, "application/pdf", fileName);

                    default:
                        return BadRequest("Invalid export format. Supported formats: excel, csv, pdf");
                }
            }
            catch (Exception ex)
            {
                // Log the error
                return StatusCode(500, "Error generating export file: " + ex.Message);
            }
        }

        // GET: Appointment/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var appointment = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Employee)
                .Include(a => a.Service)
                .Include(a => a.AppointmentStatus)
                .Include(a => a.Visit)
                .Include(a => a.Bills)
                .FirstOrDefaultAsync(m => m.AppointmentId == id);

            if (appointment == null)
            {
                return NotFound();
            }

            // Get workflow actions
            var workflowActions = await _workflowService.GetAppointmentWorkflowActions(id.Value);
            ViewBag.WorkflowActions = workflowActions;

            return View(appointment);
        }

        // GET: Appointment/Create
        // The form itself takes the patient from the address, if one is named there.
        public async Task<IActionResult> Create(long? patientId)
        {
            await LoadFormLists();
            return View();
        }

        // POST: Appointment/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("PatientId,EmployeeId,ServiceId,RoomId,AppointmentStatusId,StartTime,TreatmentNotes")] Appointment appointment)
        {
            await ValidateBooking(appointment);

            if (ModelState.IsValid)
            {
                appointment.CreatedAt = DateTime.UtcNow;
                appointment.CreatedBy = GetCurrentUserId();
                _context.Add(appointment);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "نوبت با موفقیت ثبت شد.";
                return RedirectToAction(nameof(Index));
            }

            await LoadFormLists();
            return View(appointment);
        }

        // GET: Appointment/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var appointment = await _context.Appointments.FindAsync(id.Value);
            if (appointment == null)
            {
                return NotFound();
            }

            await LoadFormLists();
            return View(appointment);
        }

        // POST: Appointment/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("AppointmentId,PatientId,EmployeeId,ServiceId,RoomId,AppointmentStatusId,StartTime,TreatmentNotes")] Appointment appointment)
        {
            if (id != appointment.AppointmentId)
            {
                return NotFound();
            }

            var existing = await _context.Appointments.FindAsync(id);
            if (existing == null)
            {
                return NotFound();
            }

            // Only re-check availability when the slot itself changes, so that the status or
            // notes of an older appointment can always be edited.
            var slotChanged = existing.StartTime != appointment.StartTime
                || existing.EmployeeId != appointment.EmployeeId
                || existing.RoomId != appointment.RoomId
                || existing.ServiceId != appointment.ServiceId;
            await ValidateBooking(appointment, checkConflicts: slotChanged);

            if (ModelState.IsValid)
            {
                // Copy only what the form edits; everything else on the record is kept.
                existing.PatientId = appointment.PatientId;
                existing.EmployeeId = appointment.EmployeeId;
                existing.ServiceId = appointment.ServiceId;
                existing.RoomId = appointment.RoomId;
                existing.AppointmentStatusId = appointment.AppointmentStatusId;
                existing.TreatmentNotes = appointment.TreatmentNotes;
                if (slotChanged)
                {
                    existing.StartTime = appointment.StartTime;
                    existing.EndTime = appointment.EndTime;
                    existing.ClinicBranchId = appointment.ClinicBranchId;
                    // The patient needs a reminder of the new time.
                    (existing.ReminderSent, existing.ReminderSentAt) = (false, null);
                }
                existing.UpdatedAt = DateTime.UtcNow;
                existing.UpdatedBy = GetCurrentUserId();

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "نوبت با موفقیت به‌روزرسانی شد.";
                return RedirectToAction(nameof(Index));
            }

            await LoadFormLists();
            return View(appointment);
        }

        // GET: Appointment/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var appointment = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Employee)
                .Include(a => a.Service)
                .Include(a => a.AppointmentStatus)
                .FirstOrDefaultAsync(m => m.AppointmentId == id);

            if (appointment == null)
            {
                return NotFound();
            }

            return View(appointment);
        }

        // POST: Appointment/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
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
        public async Task<IActionResult> Cancel(long id)
        {
            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment != null)
            {
                appointment.AppointmentStatusId = AppointmentStatus.Cancelled_4;
                appointment.UpdatedAt = DateTime.UtcNow;
                appointment.UpdatedBy = GetCurrentUserId();
                _context.Update(appointment);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "نوبت با موفقیت لغو شد.";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Appointment/Complete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(long id)
        {
            var appointment = await _context.Appointments.FindAsync(id);
            if (appointment != null)
            {
                appointment.AppointmentStatusId = AppointmentStatus.Completed_2;
                appointment.UpdatedAt = DateTime.UtcNow;
                appointment.UpdatedBy = GetCurrentUserId();
                _context.Update(appointment);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "نوبت با موفقیت تکمیل شد.";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Appointment/CreateVisit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateVisit(long id)
        {
            var currentUserId = GetCurrentUserId();

            var result = await _workflowService.ConvertAppointmentToVisit(id, currentUserId);

            if (result.IsSuccess)
            {
                TempData["SuccessMessage"] = result.Message;
                return RedirectToAction("Details", "Visit", new { id = result.Data?.VisitId });
            }
            else
            {
                TempData["ErrorMessage"] = result.ErrorMessage;
                return RedirectToAction("Details", new { id });
            }
        }

        // POST: Appointment/GenerateBill/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> GenerateBill(long id)
        {
            var currentUserId = GetCurrentUserId();

            var result = await _workflowService.GenerateBillFromAppointment(id, currentUserId);

            if (result.IsSuccess)
            {
                TempData["SuccessMessage"] = result.Message;
                return RedirectToAction("Details", "Bill", new { id = result.Data?.BillId });
            }
            else
            {
                TempData["ErrorMessage"] = result.ErrorMessage;
                return RedirectToAction("Details", new { id });
            }
        }

        // GET: Appointment/Calendar
        public async Task<IActionResult> Calendar(DateTime? date, string view = "weekly", long? employeeId = null)
        {
            var day = (date ?? DateTime.Today).Date;
            var page = new CalendarViewModel { Date = day, Monthly = view == "monthly", EmployeeId = employeeId };
            var persian = new System.Globalization.PersianCalendar();
            if (page.Monthly)
            {
                page.From = day.AddDays(1 - persian.GetDayOfMonth(day));
                page.To = persian.AddMonths(page.From, 1);
            }
            else
            {
                page.From = day.AddDays(-(((int)day.DayOfWeek + 1) % 7)); // weeks start on Saturday
                page.To = page.From.AddDays(7);
            }
            page.Employees = await _context.Employees.Where(e => e.IsActive && !e.IsDeleted).OrderBy(e => e.LastName)
                .Select(e => new SelectListItem($"{e.FirstName} {e.LastName}", e.EmployeeId.ToString(), e.EmployeeId == employeeId)).ToListAsync();
            page.Days = (await _clinicBranchService.ApplyClinicBranchFilter(_context.Appointments)
                .Where(a => a.StartTime >= page.From && a.StartTime < page.To && a.AppointmentStatusId != AppointmentStatus.Cancelled_4
                    && (employeeId == null || a.EmployeeId == employeeId))
                .OrderBy(a => a.StartTime)
                .Select(a => new CalendarItem(a.AppointmentId, a.StartTime, a.EndTime, a.AppointmentStatusId, a.Patient.FirstName + " " + a.Patient.LastName,
                    a.Service.Name, a.Employee.FirstName + " " + a.Employee.LastName, a.Room.RoomTitle))
                .ToListAsync()).ToLookup(a => a.Start.Date);
            return View("Calendar", page);
        }

        // GET: Appointment/Weekly
        public Task<IActionResult> Weekly(DateTime? date) => Calendar(date);

        // POST: Appointment/Remind/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remind(long id)
        {
            var appointment = await _context.Appointments.AsNoTracking().FirstOrDefaultAsync(a => a.AppointmentId == id);
            if (appointment == null)
            {
                return NotFound();
            }
            var result = appointment.StartTime < DateTime.Now || appointment.AppointmentStatusId is AppointmentStatus.Cancelled_4 or AppointmentStatus.NoShow_5 or AppointmentStatus.Completed_2
                ? NotificationResult.Failure("این نوبت دیگر در پیش نیست") : await _notifications.RemindOfAppointment(id);
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }

        // GET: Appointment/CreateRecurring
        public async Task<IActionResult> CreateRecurring()
        {
            await LoadRecurringLists();

            return View();
        }

        // POST: Appointment/CreateRecurring
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateRecurring(AppointmentRecurrenceViewModel model)
        {
            if (!model.EndDate.HasValue && !model.Occurrences.HasValue)
            {
                ModelState.AddModelError(nameof(model.Occurrences), "Enter an end date or a number of occurrences.");
            }

            if (!ModelState.IsValid)
            {
                await LoadRecurringLists();
                return View(model);
            }

            var currentUserId = GetCurrentUserId();

            try
            {
                // Create base appointment
                var baseAppointment = new Appointment
                {
                    PatientId = model.PatientId,
                    EmployeeId = model.EmployeeId,
                    ServiceId = model.ServiceId,
                    RoomId = model.RoomId!.Value,
                    StartTime = model.StartDate.ToDateTime(model.StartTime),
                    AppointmentStatusId = AppointmentStatus.Scheduled_3,
                    PatientNotes = model.Notes,
                    ClinicalNotes = model.Notes,
                    TreatmentNotes = model.Notes,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = currentUserId
                };

                await _appointmentService.ApplyBookingDetails(baseAppointment);

                // Check for conflicts
                var conflicts = await _appointmentService.DetectConflicts(baseAppointment);
                if (conflicts.Any())
                {
                    ModelState.AddModelError("", "Cannot create recurring appointments due to conflicts: " + string.Join(", ", conflicts));
                    await LoadRecurringLists();
                    return View(model);
                }

                _context.Appointments.Add(baseAppointment);
                await _context.SaveChangesAsync();

                // Create recurrence pattern
                var recurrence = new AppointmentRecurrence
                {
                    BaseAppointmentId = baseAppointment.AppointmentId,
                    RecurrencePattern = model.RecurrencePattern,
                    Interval = model.Interval,
                    DaysOfWeek = model.DaysOfWeek,
                    EndDate = model.EndDate,
                    Occurrences = model.Occurrences,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = currentUserId
                };

                var createdIds = await _appointmentService.CreateRecurringAppointments(baseAppointment, recurrence, currentUserId);

                TempData["SuccessMessage"] = $"Recurring appointments created successfully. {createdIds.Count + 1} appointments scheduled.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Error creating recurring appointments: " + ex.Message);
                await LoadRecurringLists();
                return View(model);
            }
        }

        // GET: Appointment/Reschedule/5
        public async Task<IActionResult> Reschedule(long id, DateTime? date, long? roomId)
        {
            var appointment = await FindWithNames(id);
            return appointment == null ? NotFound() : await RescheduleForm(appointment, (date ?? appointment.StartTime).Date, roomId ?? appointment.RoomId, null);
        }

        // POST: Appointment/Reschedule/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName(nameof(Reschedule))]
        public async Task<IActionResult> SaveReschedule(long id, DateTime date, TimeOnly? time, long roomId)
        {
            var appointment = await FindWithNames(id);
            if (appointment == null)
            {
                return NotFound();
            }
            if (time == null || !ModelState.IsValid)
            {
                ModelState.Clear();
                ModelState.AddModelError("", "تاریخ و ساعت جدید را انتخاب کنید.");
                return await RescheduleForm(appointment, date == default ? DateTime.Today : date.Date, roomId, null);
            }
            var problems = await _appointmentService.Reschedule(appointment, date.Date.Add(time.Value.ToTimeSpan()), roomId, GetCurrentUserId());
            if (problems.Count > 0)
            {
                problems.ForEach(p => ModelState.AddModelError("", p));
                return await RescheduleForm(appointment, date.Date, roomId, time);
            }
            TempData["SuccessMessage"] = "زمان نوبت تغییر کرد.";
            return RedirectToAction(nameof(Details), new { id });
        }

        private Task<Appointment?> FindWithNames(long id) => _context.Appointments.Include(a => a.Patient).Include(a => a.Employee).Include(a => a.Service).Include(a => a.Room)
            .FirstOrDefaultAsync(a => a.AppointmentId == id);

        private async Task<IActionResult> RescheduleForm(Appointment appointment, DateTime day, long roomId, TimeOnly? time)
        {
            var duration = appointment.Service.Duration > 0 ? appointment.Service.Duration : 60;
            return View("Reschedule", new RescheduleViewModel
            {
                Appointment = appointment, Date = day, Time = time, RoomId = roomId, Duration = duration,
                FreeTimes = await _appointmentService.FreeTimes(day, appointment.EmployeeId, roomId, duration, appointment.AppointmentId),
                Rooms = await _context.Rooms.Where(r => r.IsActive || r.RoomId == appointment.RoomId).OrderBy(r => r.RoomTitle)
                    .Select(r => new SelectListItem(r.RoomTitle, r.RoomId.ToString(), r.RoomId == roomId)).ToListAsync()
            });
        }

        // POST: Appointment/MarkNoShow/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkNoShow(long id, int noShowReasonId)
        {
            var currentUserId = GetCurrentUserId();

            try
            {
                await _appointmentService.MarkAsNoShow(id, noShowReasonId, currentUserId);
                TempData["SuccessMessage"] = "Appointment marked as no-show.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error marking appointment as no-show: " + ex.Message;
            }

            return RedirectToAction("Details", new { id });
        }

        // GET: Appointment/AddToWaitlist
        public IActionResult AddToWaitlist()
        {
            ViewData["Patients"] = _context.Patients.Where(p => !p.IsDeleted).ToList();
            ViewData["Services"] = _context.Services.Where(s => s.IsActive).ToList();
            ViewData["Employees"] = _context.Employees.Where(e => e.IsActive).ToList();

            return View();
        }

        // POST: Appointment/AddToWaitlist
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToWaitlist(WaitlistViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewData["Patients"] = _context.Patients.Where(p => !p.IsDeleted).ToList();
                ViewData["Services"] = _context.Services.Where(s => s.IsActive).ToList();
                ViewData["Employees"] = _context.Employees.Where(e => e.IsActive).ToList();
                return View(model);
            }

            var currentUserId = GetCurrentUserId();

            var waitlist = new Waitlist
            {
                PatientId = model.PatientId,
                ServiceId = model.ServiceId,
                EmployeeId = model.EmployeeId,
                PreferredDateFrom = model.PreferredDateFrom,
                PreferredDateTo = model.PreferredDateTo,
                PreferredTimeFrom = model.PreferredTimeFrom,
                PreferredTimeTo = model.PreferredTimeTo,
                Priority = model.Priority,
                Notes = model.Notes,
                Status = "Active",
                AddedAt = DateTime.UtcNow,
                CreatedBy = currentUserId,
                ExpiresAt = DateTime.UtcNow.AddDays(30) // Default 30 days
            };

            try
            {
                await _appointmentService.AddToWaitlist(waitlist);
                TempData["SuccessMessage"] = "Patient added to waitlist successfully.";
                return RedirectToAction("Index", "Waitlist");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Error adding to waitlist: " + ex.Message);
                ViewData["Patients"] = _context.Patients.Where(p => !p.IsDeleted).ToList();
                ViewData["Services"] = _context.Services.Where(s => s.IsActive).ToList();
                ViewData["Employees"] = _context.Employees.Where(e => e.IsActive).ToList();
                return View(model);
            }
        }

        private long GetCurrentUserId() =>
            long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new InvalidOperationException("The signed-in user has no ID."));

        /// <summary>
        /// Checks the submitted booking, fills in its end time and branch, and looks for double bookings.
        /// </summary>
        private async Task ValidateBooking(Appointment appointment, bool checkConflicts = true)
        {
            // These are set by the server, not by the form.
            ModelState.Remove(nameof(Appointment.EndTime));

            if (appointment.StartTime == default)
            {
                ModelState.AddModelError(nameof(Appointment.StartTime), "تاریخ و زمان نوبت الزامی است.");
            }
            if (!await _context.Patients.AnyAsync(p => p.PatientId == appointment.PatientId && !p.IsDeleted))
            {
                ModelState.AddModelError(nameof(Appointment.PatientId), "بیمار را انتخاب کنید.");
            }
            if (!await _context.Employees.AnyAsync(e => e.EmployeeId == appointment.EmployeeId))
            {
                ModelState.AddModelError(nameof(Appointment.EmployeeId), "پزشک را انتخاب کنید.");
            }
            if (!await _context.Services.AnyAsync(v => v.ServiceId == appointment.ServiceId))
            {
                ModelState.AddModelError(nameof(Appointment.ServiceId), "خدمت را انتخاب کنید.");
            }
            if (!await _context.Rooms.AnyAsync(r => r.RoomId == appointment.RoomId))
            {
                ModelState.AddModelError(nameof(Appointment.RoomId), "اتاق را انتخاب کنید.");
            }
            if (!await _context.AppointmentStatuses.AnyAsync(t => t.AppointmentStatusId == appointment.AppointmentStatusId))
            {
                ModelState.AddModelError(nameof(Appointment.AppointmentStatusId), "وضعیت را انتخاب کنید.");
            }

            if (!ModelState.IsValid)
            {
                return;
            }

            await _appointmentService.ApplyBookingDetails(appointment);

            var takesUpSlot = appointment.AppointmentStatusId != AppointmentStatus.Cancelled_4
                && appointment.AppointmentStatusId != AppointmentStatus.NoShow_5;
            if (checkConflicts && takesUpSlot)
            {
                foreach (var conflict in await _appointmentService.DetectConflicts(appointment))
                {
                    ModelState.AddModelError("", conflict);
                }
            }
        }

        private async Task LoadFormLists()
        {
            ViewBag.Patients = await _context.Patients
                .Where(p => !p.IsDeleted)
                .OrderBy(p => p.FirstName)
                .ThenBy(p => p.LastName)
                .Select(p => new { Value = p.PatientId, Text = $"{p.FirstName} {p.LastName}" })
                .ToListAsync();

            ViewBag.Employees = await _context.Employees
                .Where(e => e.IsActive)
                .OrderBy(e => e.FirstName)
                .ThenBy(e => e.LastName)
                .Select(e => new { Value = e.EmployeeId, Text = $"{e.FirstName} {e.LastName} - {e.Specialization}" })
                .ToListAsync();

            ViewBag.Services = await _context.Services
                .Where(v => v.IsActive)
                .OrderBy(v => v.Name)
                .Select(v => new { Value = v.ServiceId, Text = v.Name })
                .ToListAsync();

            ViewBag.Rooms = await _context.Rooms
                .Where(r => r.IsActive)
                .OrderBy(r => r.RoomTitle)
                .Select(r => new { Value = r.RoomId, Text = r.RoomTitle })
                .ToListAsync();

            ViewBag.AppointmentStatuses = await _context.AppointmentStatuses
                .OrderBy(t => t.AppointmentStatusId)
                .ToListAsync();
        }

        private async Task LoadRecurringLists()
        {
            await LoadFormLists();
            foreach (var list in new[] { "Patients", "Employees", "Services", "Rooms" })
            {
                ViewData[list] = new SelectList((System.Collections.IEnumerable)ViewData[list]!, "Value", "Text");
            }
        }
    }
}
