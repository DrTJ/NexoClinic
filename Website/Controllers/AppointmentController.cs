using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Helpers;
using RoyaClinic.Website.Models;
using RoyaClinic.Website.Services;
using System.Security.Claims;

namespace RoyaClinic.Website.Controllers
{
    public class AppointmentController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly WorkflowService _workflowService;
        private readonly AppointmentService _appointmentService;
        private readonly ExportService _exportService;
        private readonly ClinicBranchService _clinicBranchService;

        public AppointmentController(ClinicDataContext context, WorkflowService workflowService, AppointmentService appointmentService, ExportService exportService, ClinicBranchService clinicBranchService)
        {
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
            ViewBag.StatusOptions = new List<string> { "Pending", "Confirmed", "Completed", "Cancelled", "No-Show" };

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
        public IActionResult Create()
        {
            ViewBag.Patients = _context.Patients
                .OrderBy(p => p.FirstName)
                .ThenBy(p => p.LastName)
                .Select(p => new { Value = p.PatientId, Text = $"{p.FirstName} {p.LastName}" })
                .ToList();

            ViewBag.Employees = _context.Employees
                .Where(e => e.IsActive)
                .OrderBy(e => e.FirstName)
                .ThenBy(e => e.LastName)
                .Select(e => new { Value = e.EmployeeId, Text = $"{e.FirstName} {e.LastName} - {e.Specialization}" })
                .ToList();

            ViewBag.Services = _context.Services
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new { Value = s.ServiceId, Text = s.Name })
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
                .Select(p => new { Value = p.PatientId, Text = $"{p.FirstName} {p.LastName}" })
                .ToList();

            ViewBag.Employees = _context.Employees
                .Where(e => e.IsActive)
                .OrderBy(e => e.FirstName)
                .ThenBy(e => e.LastName)
                .Select(e => new { Value = e.EmployeeId, Text = $"{e.FirstName} {e.LastName} - {e.Specialization}" })
                .ToList();

            ViewBag.Services = _context.Services
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new { Value = s.ServiceId, Text = s.Name })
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
                .Select(p => new { Value = p.PatientId, Text = $"{p.FirstName} {p.LastName}" })
                .ToList();

            ViewBag.Employees = _context.Employees
                .Where(e => e.IsActive)
                .OrderBy(e => e.FirstName)
                .ThenBy(e => e.LastName)
                .Select(e => new { Value = e.EmployeeId, Text = $"{e.FirstName} {e.LastName} - {e.Specialization}" })
                .ToList();

            ViewBag.Services = _context.Services
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new { Value = s.ServiceId, Text = s.Name })
                .ToList();

            ViewBag.StatusOptions = new List<string> { "Pending", "Confirmed", "Completed", "Cancelled", "No-Show" };

            return View(appointment);
        }

        // POST: Appointment/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,PatientId,EmployeeId,ServiceId,AppointmentDate,AppointmentTime,Status,Notes,CreatedAt,CreatedBy,UpdatedBy")] Appointment appointment)
        {
            if (id != appointment.AppointmentId)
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
                    if (!AppointmentExists(appointment.AppointmentId))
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
                .Select(p => new { Value = p.PatientId, Text = $"{p.FirstName} {p.LastName}" })
                .ToList();

            ViewBag.Employees = _context.Employees
                .Where(e => e.IsActive)
                .OrderBy(e => e.FirstName)
                .ThenBy(e => e.LastName)
                .Select(e => new { Value = e.EmployeeId, Text = $"{e.FirstName} {e.LastName} - {e.Specialization}" })
                .ToList();

            ViewBag.Services = _context.Services
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new { Value = s.ServiceId, Text = s.Name })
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
                appointment.AppointmentStatusId = AppointmentStatus.Cancelled_4;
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
                appointment.AppointmentStatusId = AppointmentStatus.Completed_2;
                appointment.UpdatedAt = DateTime.UtcNow;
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
            var currentUserId = (long)(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0"));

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
            var currentUserId = (long)(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0"));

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
        public async Task<IActionResult> Calendar(DateTime? date, string view = "monthly")
        {
            var targetDate = date ?? DateTime.Today;
            var startDate = view == "weekly" ? GetStartOfWeek(targetDate) : new DateTime(targetDate.Year, targetDate.Month, 1);
            var endDate = view == "weekly" ? startDate.AddDays(6) : startDate.AddMonths(1).AddDays(-1);

            var appointments = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Employee)
                .Include(a => a.Service)
                .Include(a => a.Room)
                .Where(a => a.StartTime >= startDate &&
                           a.StartTime <= endDate &&
                           a.AppointmentStatusId != AppointmentStatus.Cancelled_4)
                .OrderBy(a => a.StartTime)
                .ToListAsync();

            ViewData["CurrentDate"] = targetDate;
            ViewData["ViewType"] = view;
            ViewData["StartDate"] = startDate;
            ViewData["EndDate"] = endDate;

            return View(appointments);
        }

        // GET: Appointment/Weekly
        public async Task<IActionResult> Weekly(DateTime? date)
        {
            return await Calendar(date, "weekly");
        }

        // GET: Appointment/CreateRecurring
        public IActionResult CreateRecurring()
        {
            ViewData["Patients"] = _context.Patients.Where(p => !p.IsDeleted).ToList();
            ViewData["Employees"] = _context.Employees.Where(e => e.IsActive).ToList();
            ViewData["Services"] = _context.Services.Where(s => s.IsActive).ToList();
            ViewData["Rooms"] = _context.Rooms.Where(r => r.IsActive).ToList();

            return View();
        }

        // POST: Appointment/CreateRecurring
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateRecurring(AppointmentRecurrenceViewModel model)
        {
            if (!ModelState.IsValid)
            {
                ViewData["Patients"] = _context.Patients.Where(p => !p.IsDeleted).ToList();
                ViewData["Employees"] = _context.Employees.Where(e => e.IsActive).ToList();
                ViewData["Services"] = _context.Services.Where(s => s.IsActive).ToList();
                ViewData["Rooms"] = _context.Rooms.Where(r => r.IsActive).ToList();
                return View(model);
            }

            var currentUserId = (long)(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0"));

            try
            {
                // Create base appointment
                var baseAppointment = new Appointment
                {
                    PatientId = model.PatientId,
                    EmployeeId = model.EmployeeId,
                    ServiceId = model.ServiceId,
                    RoomId = model.RoomId ?? -1,
                    StartTime = model.StartDate.ToDateTime(model.StartTime),
                    AppointmentStatusId = AppointmentStatus.Scheduled_3,
                    PatientNotes = model.Notes,
                    ClinicalNotes = model.Notes,
                    TreatmentNotes = model.Notes,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = currentUserId
                };

                // Check for conflicts
                var conflicts = await _appointmentService.DetectConflicts(baseAppointment);
                if (conflicts.Any())
                {
                    ModelState.AddModelError("", "Cannot create recurring appointments due to conflicts: " + string.Join(", ", conflicts));
                    ViewData["Patients"] = _context.Patients.Where(p => !p.IsDeleted).ToList();
                    ViewData["Employees"] = _context.Employees.Where(e => e.IsActive).ToList();
                    ViewData["Services"] = _context.Services.Where(s => s.IsActive).ToList();
                    ViewData["Rooms"] = _context.Rooms.Where(r => r.IsActive).ToList();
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
                ViewData["Patients"] = _context.Patients.Where(p => !p.IsDeleted).ToList();
                ViewData["Employees"] = _context.Employees.Where(e => e.IsActive).ToList();
                ViewData["Services"] = _context.Services.Where(s => s.IsActive).ToList();
                ViewData["Rooms"] = _context.Rooms.Where(r => r.IsActive).ToList();
                return View(model);
            }
        }

        // GET: Appointment/Reschedule/5
        public async Task<IActionResult> Reschedule(int id)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Employee)
                .Include(a => a.Service)
                .Include(a => a.Room)
                .FirstOrDefaultAsync(a => a.AppointmentId == id);

            if (appointment == null)
            {
                return NotFound();
            }

            var viewModel = new RescheduleViewModel
            {
                AppointmentId = appointment.AppointmentId,
                PatientName = $"{appointment.Patient.FirstName} {appointment.Patient.LastName}",
                EmployeeName = $"{appointment.Employee.FirstName} {appointment.Employee.LastName}",
                ServiceName = appointment.Service.Name,
                CurrentDate = appointment.StartTime.ToDateOnly(),
                CurrentTime = appointment.StartTime.ToTimeOnly(),
                NewDate = appointment.StartTime.ToDateOnly(),
                NewTime = appointment.StartTime.ToTimeOnly(),
                RoomId = appointment.RoomId
            };

            ViewData["AvailableTimeSlots"] = await _appointmentService.GetAvailableTimeSlots(appointment.EmployeeId, appointment.StartTime);
            ViewData["AvailableRooms"] = await _appointmentService.GetAvailableRooms(appointment.StartTime);

            return View(viewModel);
        }

        // POST: Appointment/Reschedule/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reschedule(int id, RescheduleViewModel model)
        {
            if (id != model.AppointmentId)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                var appointment = await _context.Appointments
                    .Include(a => a.Patient)
                    .Include(a => a.Employee)
                    .Include(a => a.Service)
                    .FirstOrDefaultAsync(a => a.AppointmentId == id);

                if (appointment != null)
                {
                    model.PatientName = $"{appointment.Patient.FirstName} {appointment.Patient.LastName}";
                    model.EmployeeName = $"{appointment.Employee.FirstName} {appointment.Employee.LastName}";
                    model.ServiceName = appointment.Service.Name;
                    model.CurrentDate = appointment.StartTime.ToDateOnly();
                    model.CurrentTime = appointment.StartTime.ToTimeOnly();
                }

                var dateTime = model.NewDate.ToDateTime(model.NewTime);

                ViewData["AvailableTimeSlots"] = await _appointmentService.GetAvailableTimeSlots(model.EmployeeId, dateTime);
                ViewData["AvailableRooms"] = await _appointmentService.GetAvailableRooms(dateTime);
                return View(model);
            }

            try
            {
                var success = await _appointmentService.RescheduleAppointment(id, model.NewDate, model.NewTime, (long)(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0")));

                if (success)
                {
                    TempData["SuccessMessage"] = "Appointment rescheduled successfully.";
                    return RedirectToAction("Details", new { id });
                }
                else
                {
                    ModelState.AddModelError("", "Cannot reschedule appointment due to scheduling conflicts.");
                    var appointment = await _context.Appointments
                        .Include(a => a.Patient)
                        .Include(a => a.Employee)
                        .Include(a => a.Service)
                        .FirstOrDefaultAsync(a => a.AppointmentId == id);

                    if (appointment != null)
                    {
                        model.PatientName = $"{appointment.Patient.FirstName} {appointment.Patient.LastName}";
                        model.EmployeeName = $"{appointment.Employee.FirstName} {appointment.Employee.LastName}";
                        model.ServiceName = appointment.Service.Name;
                        model.CurrentDate = appointment.StartTime.ToDateOnly();
                        model.CurrentTime = appointment.StartTime.ToTimeOnly();
                    }

                    ViewData["AvailableTimeSlots"] = await _appointmentService.GetAvailableTimeSlots(model.EmployeeId, model.NewDate.ToDateTime(model.NewTime));
                    ViewData["AvailableRooms"] = await _appointmentService.GetAvailableRooms(model.NewDate.ToDateTime(model.NewTime));
                    return View(model);
                }
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Error rescheduling appointment: " + ex.Message);
                return View(model);
            }
        }

        // POST: Appointment/MarkNoShow/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkNoShow(int id, int noShowReasonId)
        {
            var currentUserId = (long)(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0"));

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

            var currentUserId = (long)(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0"));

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

        private DateTime GetStartOfWeek(DateTime date)
        {
            var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
            return date.AddDays(-1 * diff).Date;
        }

        private bool AppointmentExists(long id)
        {
            return _context.Appointments.Any(e => e.AppointmentId == id);
        }
    }
}
