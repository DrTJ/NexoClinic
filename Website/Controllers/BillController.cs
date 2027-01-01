using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Authorization;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.ReceptionistOrAdminPolicy)]
    public class BillController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly BillingService _billingService;
        private readonly ExportService _exportService;
        private readonly ClinicBranchService _clinicBranchService;
        private readonly ILogger<BillController> _logger;

        public BillController(ClinicDataContext context, BillingService billingService, ExportService exportService, ClinicBranchService clinicBranchService, ILogger<BillController> logger)
        {
            _context = context;
            _billingService = billingService;
            _exportService = exportService;
            _clinicBranchService = clinicBranchService;
            _logger = logger;
        }

        // GET: Bill
        public async Task<IActionResult> Index(
            string? searchString,
            int? statusFilter,
            long? patientFilter,
            DateTime? dateFrom,
            DateTime? dateTo,
            bool? isPaidFilter,
            int page = 1,
            int pageSize = 20)
        {
            try
            {
                var bills = _context.Bills
                    .Include(b => b.Patient)
                    .Include(b => b.BillStatus)
                    .Include(b => b.PaymentMethod)
                    .Include(b => b.Service)
                    .Include(b => b.Appointment)
                    .Include(b => b.Visit)
                    .AsQueryable();

                // Apply clinic branch filtering
                bills = _clinicBranchService.ApplyClinicBranchFilter(bills);

                // Apply search filter
                if (!string.IsNullOrEmpty(searchString))
                {
                    bills = bills.Where(b =>
                        b.BillNumber.Contains(searchString) ||
                        b.Patient.FirstName.Contains(searchString) ||
                        b.Patient.LastName.Contains(searchString));
                }

                // Apply status filter
                if (statusFilter.HasValue)
                {
                    bills = bills.Where(b => b.BillStatusId == statusFilter.Value);
                }

                // Apply patient filter
                if (patientFilter.HasValue)
                {
                    bills = bills.Where(b => b.PatientId == patientFilter.Value);
                }

                // Apply date range filter
                if (dateFrom.HasValue)
                {
                    bills = bills.Where(b => b.CreatedAt >= dateFrom.Value.Date);
                }
                if (dateTo.HasValue)
                {
                    bills = bills.Where(b => b.CreatedAt <= dateTo.Value.Date.AddDays(1));
                }

                // Apply payment status filter
                if (isPaidFilter.HasValue)
                {
                    bills = bills.Where(b => b.IsPaid == isPaidFilter.Value);
                }

                // Order by creation date (newest first)
                bills = bills.OrderByDescending(b => b.CreatedAt);

                // Get total count for pagination
                var totalCount = await bills.CountAsync();
                var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

                // Apply pagination
                var billsList = await bills
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                // Calculate outstanding balances
                foreach (var bill in billsList)
                {
                    bill.PatientPayAmount = await _billingService.CalculateOutstandingBalance(bill.Id);
                }

                // ViewBag data for filters
                ViewBag.SearchString = searchString;
                ViewBag.StatusFilter = statusFilter;
                ViewBag.PatientFilter = patientFilter;
                ViewBag.DateFrom = dateFrom?.ToString("yyyy-MM-dd");
                ViewBag.DateTo = dateTo?.ToString("yyyy-MM-dd");
                ViewBag.IsPaidFilter = isPaidFilter;

                ViewBag.StatusOptions = await _context.BillStatuses
                    .OrderBy(s => s.StatusName)
                    .Select(s => new SelectListItem { Value = s.BillStatusId.ToString(), Text = s.StatusName })
                    .ToListAsync();

                ViewBag.PatientOptions = await _context.Patients
                    .Where(p => !p.IsDeleted)
                    .OrderBy(p => p.FirstName)
                    .ThenBy(p => p.LastName)
                    .Select(p => new SelectListItem
                    {
                        Value = p.PatientId.ToString(),
                        Text = $"{p.FirstName} {p.LastName} ({p.PatientCode})"
                    })
                    .ToListAsync();

                ViewBag.CurrentPage = page;
                ViewBag.TotalPages = totalPages;
                ViewBag.PageSize = pageSize;
                ViewBag.TotalCount = totalCount;

                return View(billsList);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading bills index");
                TempData["ErrorMessage"] = "خطا در بارگذاری لیست صورتحساب‌ها";
                return View(new List<Bill>());
            }
        }

        // GET: Bill/Export
        public async Task<IActionResult> Export(string format = "excel", DateTime? startDate = null, DateTime? endDate = null, int? statusFilter = null)
        {
            try
            {
                var fileName = $"bills_{DateTime.Now:yyyyMMdd_HHmmss}";
                byte[] fileBytes;

                switch (format.ToLower())
                {
                    case "excel":
                        fileBytes = await _exportService.ExportBillsToExcel(startDate, endDate);
                        fileName += ".xlsx";
                        return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);

                    case "csv":
                        var billsQuery = _context.Bills
                            .Include(b => b.Patient)
                            .Include(b => b.Visit)
                                .ThenInclude(v => v.Appointment)
                                    .ThenInclude(a => a.Patient)
                            .Include(b => b.BillStatus)
                            .Include(b => b.PaymentMethod)
                            .AsQueryable();

                        if (startDate.HasValue)
                            billsQuery = billsQuery.Where(b => b.CreatedAt.Date >= startDate.Value.Date);
                        if (endDate.HasValue)
                            billsQuery = billsQuery.Where(b => b.CreatedAt.Date <= endDate.Value.Date);
                        if (statusFilter.HasValue)
                            billsQuery = billsQuery.Where(b => b.BillStatusId == statusFilter.Value);

                        var headers = new[] { "Bill Number", "Patient", "Total Cost", "Insurance Coverage", "Patient Pay", "Status", "Due Date", "Created Date", "Payment Method" };
                        fileBytes = await _exportService.ExportToCsv(billsQuery, headers, b =>
                        {
                            var patientName = b.Patient != null ? $"{b.Patient.FirstName} {b.Patient.LastName}" :
                                b.Visit?.Appointment?.Patient != null ? $"{b.Visit.Appointment.Patient.FirstName} {b.Visit.Appointment.Patient.LastName}" : "N/A";
                            return new object[] {
                                b.BillNumber,
                                patientName,
                                b.TotalCost,
                                b.InsuranceCoverageAmount,
                                b.PatientPayAmount > 0 ? b.PatientPayAmount : b.TotalCost - b.InsuranceCoverageAmount,
                                b.BillStatus?.StatusName ?? "",
                                b.DueDate?.ToString("yyyy-MM-dd") ?? "",
                                b.CreatedAt.ToString("yyyy-MM-dd"),
                                b.PaymentMethod?.MethodName ?? ""
                            };
                        });
                        fileName += ".csv";
                        return File(fileBytes, "text/csv", fileName);

                    case "pdf":
                        billsQuery = _context.Bills
                            .Include(b => b.Patient)
                            .Include(b => b.Visit)
                                .ThenInclude(v => v.Appointment)
                                    .ThenInclude(a => a.Patient)
                            .Include(b => b.BillStatus)
                            .Include(b => b.PaymentMethod);

                        if (startDate.HasValue)
                            billsQuery = billsQuery.Where(b => b.CreatedAt.Date >= startDate.Value.Date);
                        if (endDate.HasValue)
                            billsQuery = billsQuery.Where(b => b.CreatedAt.Date <= endDate.Value.Date);
                        if (statusFilter.HasValue)
                            billsQuery = billsQuery.Where(b => b.BillStatusId == statusFilter.Value);

                        headers = new[] { "Bill #", "Patient", "Total", "Patient Pay", "Status", "Due Date", "Created" };
                        fileBytes = await _exportService.ExportToPdf(billsQuery, "Bill List", headers, b =>
                        {
                            var patientName = b.Patient != null ? $"{b.Patient.FirstName} {b.Patient.LastName}" :
                                b.Visit?.Appointment?.Patient != null ? $"{b.Visit.Appointment.Patient.FirstName} {b.Visit.Appointment.Patient.LastName}" : "N/A";
                            return new object[] {
                                b.BillNumber,
                                patientName,
                                b.TotalCost,
                                b.PatientPayAmount > 0 ? b.PatientPayAmount : b.TotalCost - b.InsuranceCoverageAmount,
                                b.BillStatus?.StatusName ?? "",
                                b.DueDate?.ToString("yyyy-MM-dd") ?? "",
                                b.CreatedAt.ToString("yyyy-MM-dd")
                            };
                        });
                        fileName += ".pdf";
                        return File(fileBytes, "application/pdf", fileName);

                    default:
                        return BadRequest("Invalid export format. Supported formats: excel, csv, pdf");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating bill export file");
                return StatusCode(500, "Error generating export file: " + ex.Message);
            }
        }

        // GET: Bill/Details/5
        public async Task<IActionResult> Details(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            try
            {
                var bill = await _context.Bills
                    .Include(b => b.Patient)
                    .Include(b => b.BillStatus)
                    .Include(b => b.PaymentMethod)
                    .Include(b => b.Service)
                    .Include(b => b.Appointment)
                    .Include(b => b.Visit)
                    .Include(b => b.BillPayments)
                    .ThenInclude(bp => bp.BankAccount)
                    .FirstOrDefaultAsync(m => m.Id == id);

                if (bill == null)
                {
                    return NotFound();
                }

                // Calculate current outstanding balance
                ViewBag.OutstandingBalance = await _billingService.CalculateOutstandingBalance(bill.Id);

                // Add workflow context information
                if (bill.Appointment != null)
                {
                    ViewBag.WorkflowSource = "Appointment";
                    ViewBag.SourceDetails = $"نوبت در تاریخ {bill.Appointment?.StartTime:yyyy/MM/dd} با پزشک {bill.Appointment.Employee?.FirstName} {bill.Appointment.Employee?.LastName}";
                }
                else if (bill.Visit != null)
                {
                    ViewBag.WorkflowSource = "Visit";
                    ViewBag.SourceDetails = $"ویزیت در تاریخ {bill.Visit.VisitDateTime:yyyy/MM/dd} با پزشک {bill.Visit.MainPractitioner?.FirstName} {bill.Visit.MainPractitioner?.LastName}";
                }
                else
                {
                    ViewBag.WorkflowSource = "Manual";
                    ViewBag.SourceDetails = "فاکتور دستی ایجاد شده";
                }

                return View(bill);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error loading bill details for ID {id}");
                TempData["ErrorMessage"] = "خطا در بارگذاری جزئیات صورتحساب";
                return NotFound();
            }
        }

        // GET: Bill/Create
        public async Task<IActionResult> Create(long? appointmentId, long? visitId, long? patientId)
        {
            try
            {
                // If appointmentId is provided, create bill from appointment
                if (appointmentId.HasValue)
                {
                    return await CreateFromAppointment(appointmentId.Value);
                }

                // If visitId is provided, create bill from visit
                if (visitId.HasValue)
                {
                    return await CreateFromVisit(visitId.Value);
                }

                // Manual bill creation
                await PrepareCreateViewData(patientId);
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error preparing bill creation");
                TempData["ErrorMessage"] = "خطا در آماده‌سازی ایجاد صورتحساب";
                return RedirectToAction(nameof(Index));
            }
        }

        private async Task<IActionResult> CreateFromAppointment(long appointmentId)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Service)
                .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId);

            if (appointment == null)
            {
                TempData["ErrorMessage"] = "نوبت یافت نشد";
                return RedirectToAction(nameof(Index));
            }

            if (appointment.AppointmentStatusId != 2) // Not completed
            {
                TempData["ErrorMessage"] = "فقط نوبت‌های تکمیل شده قابل صدور صورتحساب هستند";
                return RedirectToAction("Details", "Appointment", new { id = appointmentId });
            }

            var existingBill = await _context.Bills.FirstOrDefaultAsync(b => b.AppointmentId == appointmentId);
            if (existingBill != null)
            {
                TempData["ErrorMessage"] = "صورتحساب برای این نوبت قبلاً صادر شده است";
                return RedirectToAction("Details", "Appointment", new { id = appointmentId });
            }

            ViewBag.Appointment = appointment;
            ViewBag.WorkflowSource = "Appointment";
            await PrepareCreateViewData(appointment.PatientId);

            return View("CreateFromAppointment", appointment);
        }

        private async Task<IActionResult> CreateFromVisit(long visitId)
        {
            var visit = await _context.Visits
                .Include(v => v.Patient)
                .Include(v => v.PatientVisitServices)
                .ThenInclude(pvs => pvs.Service)
                .FirstOrDefaultAsync(v => v.VisitId == visitId);

            if (visit == null)
            {
                TempData["ErrorMessage"] = "ویزیت یافت نشد";
                return RedirectToAction(nameof(Index));
            }

            if (visit.VisitStatus != "Completed")
            {
                TempData["ErrorMessage"] = "فقط ویزیت‌های تکمیل شده قابل صدور صورتحساب هستند";
                return RedirectToAction("Details", "Visit", new { id = visitId });
            }

            var existingBill = await _context.Bills.FirstOrDefaultAsync(b => b.VisitId == visitId);
            if (existingBill != null)
            {
                TempData["ErrorMessage"] = "صورتحساب برای این ویزیت قبلاً صادر شده است";
                return RedirectToAction("Details", "Visit", new { id = visitId });
            }

            ViewBag.Visit = visit;
            ViewBag.WorkflowSource = "Visit";
            await PrepareCreateViewData(visit.PatientId);

            return View("CreateFromVisit", visit);
        }

        private async Task PrepareCreateViewData(long? patientId = null)
        {
            ViewBag.Patients = await _context.Patients
                .Where(p => !p.IsDeleted)
                .OrderBy(p => p.FirstName)
                .ThenBy(p => p.LastName)
                .Select(p => new SelectListItem
                {
                    Value = p.PatientId.ToString(),
                    Text = $"{p.FirstName} {p.LastName} ({p.PatientCode})",
                    Selected = p.PatientId == patientId
                })
                .ToListAsync();

            ViewBag.Services = await _context.Services
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new SelectListItem
                {
                    Value = s.ServiceId.ToString(),
                    Text = $"{s.Name} - {s.Price:C}"
                })
                .ToListAsync();

            ViewBag.BillStatuses = await _context.BillStatuses
                .OrderBy(s => s.StatusName)
                .Select(s => new SelectListItem { Value = s.BillStatusId.ToString(), Text = s.StatusName })
                .ToListAsync();

            ViewBag.PaymentMethods = await _context.PaymentMethods
                .Where(pm => pm.IsActive)
                .OrderBy(pm => pm.MethodName)
                .Select(pm => new SelectListItem { Value = pm.PaymentMethodId.ToString(), Text = pm.MethodName })
                .ToListAsync();
        }

        // POST: Bill/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("PatientId,ServiceId,TotalCost,Notes,DueDate,PaymentMethodId")] Bill bill, string? workflowSource, long? appointmentId, long? visitId)
        {
            try
            {
                bill.WorkflowSource = workflowSource ?? "Manual";
                bill.AppointmentId = appointmentId;
                bill.VisitId = visitId;
                bill.BillStatusId = bill.BillStatusId == 0 ? 1 : bill.BillStatusId; // Default to Pending
                bill.IsPaid = false;
                bill.CreatedAt = DateTime.UtcNow;

                // Calculate insurance coverage
                bill.InsuranceCoverageAmount = await _billingService.CalculateInsuranceCoverage(
                    bill.PatientId, bill.ServiceId, bill.TotalCost);
                bill.PatientPayAmount = bill.TotalCost - bill.InsuranceCoverageAmount;

                // Generate bill number
                bill.BillNumber = await _billingService.GenerateBillNumber();

                if (ModelState.IsValid)
                {
                    _context.Add(bill);
                    await _context.SaveChangesAsync();

                    // Update related entities
                    if (appointmentId.HasValue)
                    {
                        var appointment = await _context.Appointments.FindAsync(appointmentId.Value);
                        if (appointment != null)
                        {
                            // appointment.BillId = bill.Id;
                            await _context.SaveChangesAsync();
                        }
                    }

                    if (visitId.HasValue)
                    {
                        var visit = await _context.Visits.FindAsync(visitId.Value);
                        if (visit != null)
                        {
                            // visit.BillId = bill.Id;
                            await _context.SaveChangesAsync();
                        }
                    }

                    TempData["SuccessMessage"] = $"صورتحساب {bill.BillNumber} با موفقیت ایجاد شد";
                    return RedirectToAction(nameof(Details), new { id = bill.Id });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating bill");
                ModelState.AddModelError("", "خطا در ایجاد صورتحساب");
            }

            await PrepareCreateViewData(bill.PatientId);
            return View(bill);
        }


        // GET: Bill/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var bill = await _context.Bills.FindAsync(id);
            if (bill == null)
            {
                return NotFound();
            }

            await PrepareCreateViewData(bill.PatientId);
            return View(bill);
        }

        // POST: Bill/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(long id, [Bind("Id,PatientId,ServiceId,TotalCost,InsuranceCoverageAmount,PatientPayAmount,BillNumber,BillStatusId,DueDate,PaymentMethodId,Notes")] Bill bill)
        {
            if (id != bill.Id)
            {
                return NotFound();
            }

            try
            {
                bill.UpdatedAt = DateTime.UtcNow;
                // TODO: Get current user ID from authentication

                if (ModelState.IsValid)
                {
                    _context.Update(bill);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = "صورتحساب با موفقیت ویرایش شد";
                    return RedirectToAction(nameof(Details), new { id = bill.Id });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error editing bill {id}");
                ModelState.AddModelError("", "خطا در ویرایش صورتحساب");
            }

            await PrepareCreateViewData(bill.PatientId);
            return View(bill);
        }

        // GET: Bill/Delete/5
        public async Task<IActionResult> Delete(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var bill = await _context.Bills
                .Include(b => b.Patient)
                .Include(b => b.BillStatus)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (bill == null)
            {
                return NotFound();
            }

            return View(bill);
        }

        // POST: Bill/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(long id)
        {
            try
            {
                var bill = await _context.Bills
                    .Include(b => b.BillPayments)
                    .FirstOrDefaultAsync(b => b.Id == id);

                if (bill == null)
                {
                    return NotFound();
                }

                // Check if bill has payments
                if (bill.BillPayments.Any())
                {
                    TempData["ErrorMessage"] = "نمی‌توان صورتحساب دارای پرداخت را حذف کرد";
                    return RedirectToAction(nameof(Details), new { id = id });
                }

                // Clear relationships
                if (bill.AppointmentId.HasValue)
                {
                    var appointment = await _context.Appointments.FindAsync(bill.AppointmentId.Value);
                    // if (appointment != null)
                    // {
                    //     appointment.BillId = null;
                    // }
                }

                if (bill.VisitId.HasValue)
                {
                    var visit = await _context.Visits.FindAsync(bill.VisitId.Value);
                    // if (visit != null)
                    // {
                    //     visit.BillId = null;
                    // }
                }

                _context.Bills.Remove(bill);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "صورتحساب با موفقیت حذف شد";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting bill {id}");
                TempData["ErrorMessage"] = "خطا در حذف صورتحساب";
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Bill/UpdateStatus/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(long id)
        {
            try
            {
                var currentUserId = 1; // TODO: Get from authentication context
                await _billingService.UpdateBillStatus(id, currentUserId);

                TempData["SuccessMessage"] = "وضعیت صورتحساب بروزرسانی شد";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating bill status {id}");
                TempData["ErrorMessage"] = "خطا در بروزرسانی وضعیت صورتحساب";
            }

            return RedirectToAction(nameof(Details), new { id = id });
        }

        // GET: Bill/PatientSummary/5
        public async Task<IActionResult> PatientSummary(long patientId)
        {
            try
            {
                var patient = await _context.Patients
                    .FirstOrDefaultAsync(p => p.PatientId == patientId && !p.IsDeleted);

                if (patient == null)
                {
                    return NotFound();
                }

                var summary = await _billingService.GetBillSummary(patientId);
                ViewBag.Patient = patient;

                return View(summary);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error loading patient bill summary for patient {patientId}");
                TempData["ErrorMessage"] = "خطا در بارگذاری خلاصه صورتحساب بیمار";
                return RedirectToAction(nameof(Index));
            }
        }

        private bool BillExists(long id)
        {
            return _context.Bills.Any(e => e.Id == id);
        }
    }
}
