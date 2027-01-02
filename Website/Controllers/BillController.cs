using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Helpers;
using System.Security.Claims;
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

        private readonly MoneyService _money;
        private readonly PriceService _prices;

        public BillController(ClinicDataContext context, BillingService billingService, ExportService exportService, ClinicBranchService clinicBranchService, ILogger<BillController> logger, MoneyService money, PriceService prices)
        {
            _prices = prices;
            _money = money;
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
                    .AsNoTracking();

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
                    bills = bills.Where(b => b.CreatedAt < dateTo.Value.Date.AddDays(1));
                }

                // Apply payment status filter
                if (isPaidFilter.HasValue)
                {
                    bills = bills.Where(b => b.IsPaid == isPaidFilter.Value);
                }

                page = Math.Max(page, 1);
                pageSize = Math.Clamp(pageSize, 1, 100);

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

                // What is still owed on each bill, worked out from its payments
                var billIds = billsList.Select(b => b.Id).ToList();
                var paid = await _context.BillPayments
                    .Where(bp => billIds.Contains(bp.BillId))
                    .GroupBy(bp => bp.BillId)
                    .Select(g => new { BillId = g.Key, Total = g.Sum(bp => bp.TotalPaid) })
                    .ToDictionaryAsync(x => x.BillId, x => x.Total);
                ViewBag.Outstanding = billsList.ToDictionary(
                    b => b.Id, b => b.PatientPayAmount - paid.GetValueOrDefault(b.Id));

                // ViewBag data for filters
                ViewBag.SearchString = searchString;
                ViewBag.StatusFilter = statusFilter;
                ViewBag.PatientFilter = patientFilter;
                ViewBag.DateFrom = dateFrom?.ToString("yyyy-MM-dd");
                ViewBag.DateTo = dateTo?.ToString("yyyy-MM-dd");
                ViewBag.IsPaidFilter = isPaidFilter;

                ViewBag.StatusOptions = (await _context.BillStatuses.OrderBy(s => s.BillStatusId).ToListAsync())
                    .Select(s => new SelectListItem { Value = s.BillStatusId.ToString(), Text = BillingDisplay.Status(s) })
                    .ToList();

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
                ViewBag.Outstanding = new Dictionary<long, decimal>();
                ViewBag.StatusOptions = ViewBag.PatientOptions = new List<SelectListItem>();
                ViewBag.CurrentPage = ViewBag.TotalPages = 1;
                ViewBag.TotalCount = 0;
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

                        var headers = new[] { "Bill Number", "Patient", $"Total Cost ({_money.Current.Title})", "Insurance Coverage", "Patient Pay", "Status", "Due Date", "Created Date", "Payment Method" };
                        fileBytes = await _exportService.ExportToCsv(billsQuery, headers, b =>
                        {
                            var patientName = b.Patient != null ? $"{b.Patient.FirstName} {b.Patient.LastName}" :
                                b.Visit?.Appointment?.Patient != null ? $"{b.Visit.Appointment.Patient.FirstName} {b.Visit.Appointment.Patient.LastName}" : "N/A";
                            return new object[] {
                                b.BillNumber,
                                patientName,
                                _money.FromStored(b.TotalCost),
                                _money.FromStored(b.InsuranceCoverageAmount),
                                _money.FromStored(b.PatientPayAmount > 0 ? b.PatientPayAmount : b.TotalCost - b.InsuranceCoverageAmount),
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
                                _money.FromStored(b.TotalCost),
                                _money.FromStored(b.PatientPayAmount > 0 ? b.PatientPayAmount : b.TotalCost - b.InsuranceCoverageAmount),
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
                    .Include(b => b.Appointment!).ThenInclude(a => a.Employee)
                    .Include(b => b.Visit!).ThenInclude(v => v.MainPractitioner)
                    .Include(b => b.BillPayments).ThenInclude(bp => bp.BankAccount)
                    .Include(b => b.BillPayments).ThenInclude(bp => bp.PaymentMethod)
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
                    ViewBag.SourceDetails = $"نوبت در تاریخ {BillingDisplay.Date(bill.Appointment.StartTime)} با پزشک {bill.Appointment.Employee?.FirstName} {bill.Appointment.Employee?.LastName}";
                }
                else if (bill.Visit != null)
                {
                    ViewBag.WorkflowSource = "Visit";
                    ViewBag.SourceDetails = $"ویزیت در تاریخ {BillingDisplay.Date(bill.Visit.VisitDateTime)} با پزشک {bill.Visit.MainPractitioner?.FirstName} {bill.Visit.MainPractitioner?.LastName}";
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

            var totalCost = (await _prices.Load(appointment.PatientId)).Get(appointment.Service, appointment.PatientId, appointment.ClinicBranchId);
            ViewBag.TotalCost = totalCost;
            ViewBag.InsuranceCoverage = await _billingService.CalculateInsuranceCoverage(
                appointment.PatientId, appointment.ServiceId, totalCost);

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

            var totalCost = (await _prices.Load(visit.PatientId)).Total(visit);
            ViewBag.TotalCost = totalCost;
            ViewBag.InsuranceCoverage = await _billingService.CalculateInsuranceCoverage(
                visit.PatientId, null, totalCost);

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

            var services = await _context.Services
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .ToListAsync();
            ViewBag.Services = services
                .Select(s => new SelectListItem
                {
                    Value = s.ServiceId.ToString(),
                    Text = $"{s.Name} - {_money.Format(s.Price)}"
                })
                .ToList();

            ViewBag.PaymentMethods = (await _context.PaymentMethods
                    .Where(pm => pm.IsActive)
                    .OrderBy(pm => pm.PaymentMethodId)
                    .ToListAsync())
                .Select(pm => new SelectListItem { Value = pm.PaymentMethodId.ToString(), Text = BillingDisplay.Method(pm) })
                .ToList();
        }

        // GET: Bill/ServicePrice - the price for this patient, in the current currency
        public async Task<IActionResult> ServicePrice(long serviceId, long patientId)
        {
            var price = await FindPrice(serviceId, patientId);
            return price == null ? NotFound() : Json(new { price = _money.Input(price.Value) });
        }

        private async Task<decimal?> FindPrice(long? serviceId, long patientId)
        {
            var service = await _context.Services.FirstOrDefaultAsync(s => s.ServiceId == serviceId);
            if (service == null)
            {
                return null;
            }
            var branchId = await GetBranchForManualBill(serviceId);
            return (await _prices.Load(patientId)).Get(service, patientId, branchId ?? 0);
        }

        // POST: Bill/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("PatientId,ServiceId,TotalCost,Notes,DueDate,PaymentMethodId")] Bill bill, int? currencyId)
        {
            var servicePrice = await FindPrice(bill.ServiceId, bill.PatientId);
            bill.TotalCost = _money.ToStored(bill.TotalCost, servicePrice, currencyId);

            // Notes are optional on the form but required in the database.
            bill.Notes ??= "";
            ModelState.Remove(nameof(Bill.Notes));

            if (bill.TotalCost <= 0)
            {
                ModelState.AddModelError(nameof(Bill.TotalCost), "مبلغ کل باید بیشتر از صفر باشد");
            }
            if (!await _context.Patients.AnyAsync(p => p.PatientId == bill.PatientId && !p.IsDeleted))
            {
                ModelState.AddModelError(nameof(Bill.PatientId), "بیمار را انتخاب کنید");
            }

            var branchId = await GetBranchForManualBill(bill.ServiceId);
            if (branchId == null)
            {
                ModelState.AddModelError("", "ابتدا یک شعبه برای کلینیک تعریف کنید");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    bill.ClinicBranchId = branchId!.Value;
                    bill.WorkflowSource = "Manual";
                    bill.InsuranceCoverageAmount = await _billingService.CalculateInsuranceCoverage(
                        bill.PatientId, bill.ServiceId, bill.TotalCost);
                    bill.PatientPayAmount = bill.TotalCost - bill.InsuranceCoverageAmount;
                    bill.DueDate ??= DateTime.UtcNow.AddDays(30);
                    bill.BillNumber = await _billingService.GenerateBillNumber();
                    bill.CreatedAt = DateTime.UtcNow;
                    bill.CreatedBy = GetCurrentUserId();
                    BillingService.ApplyPaymentStatus(bill);

                    _context.Add(bill);
                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] = $"صورتحساب {bill.BillNumber} با موفقیت ایجاد شد";
                    return RedirectToAction(nameof(Details), new { id = bill.Id });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating bill");
                    ModelState.AddModelError("", "خطا در ایجاد صورتحساب");
                }
            }

            await PrepareCreateViewData(bill.PatientId);
            return View(bill);
        }

        // POST: Bill/CreateFromSource
        // Amounts come from the appointment or visit itself, never from the form.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateFromSource(long? appointmentId, long? visitId)
        {
            try
            {
                var bill = appointmentId.HasValue
                    ? await _billingService.GenerateBillFromAppointment(appointmentId.Value, GetCurrentUserId())
                    : visitId.HasValue
                        ? await _billingService.GenerateBillFromVisit(visitId.Value, GetCurrentUserId())
                        : throw new ArgumentException("An appointment or a visit is required");

                TempData["SuccessMessage"] = $"صورتحساب {bill!.BillNumber} با موفقیت ایجاد شد";
                return RedirectToAction(nameof(Details), new { id = bill.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating bill from appointment {AppointmentId} or visit {VisitId}", appointmentId, visitId);
                TempData["ErrorMessage"] = "صدور صورتحساب انجام نشد. ممکن است قبلاً صادر شده باشد";
                return RedirectToAction(nameof(Index));
            }
        }

        private async Task<int?> GetBranchForManualBill(long? serviceId) =>
            _clinicBranchService.GetCurrentClinicBranchId()
            ?? await _context.Services
                .Where(s => s.ServiceId == serviceId)
                .Select(s => (int?)s.Department.ClinicBranchId)
                .FirstOrDefaultAsync()
            ?? await _context.ClinicBranches
                .Where(cb => !cb.IsDeleted)
                .OrderBy(cb => cb.ClinicBranchId)
                .Select(cb => (int?)cb.ClinicBranchId)
                .FirstOrDefaultAsync();

        private long GetCurrentUserId() =>
            long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new InvalidOperationException("The signed-in user has no ID."));

        // GET: Bill/Edit/5
        public async Task<IActionResult> Edit(long? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var bill = await LoadForEdit(id.Value);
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
        public async Task<IActionResult> Edit(long id, [Bind("Id,ServiceId,TotalCost,InsuranceCoverageAmount,DueDate,PaymentMethodId,Notes")] Bill form, int? currencyId, bool isCancelled = false)
        {
            if (id != form.Id)
            {
                return NotFound();
            }

            var bill = await LoadForEdit(id);
            if (bill == null)
            {
                return NotFound();
            }

            form.TotalCost = _money.ToStored(form.TotalCost, bill.TotalCost, currencyId);
            form.InsuranceCoverageAmount = _money.ToStored(form.InsuranceCoverageAmount, bill.InsuranceCoverageAmount, currencyId);

            ModelState.Remove(nameof(Bill.Notes));
            var paid = bill.BillPayments.Sum(bp => bp.TotalPaid);
            var patientPays = form.TotalCost - form.InsuranceCoverageAmount;

            if (form.TotalCost <= 0)
            {
                ModelState.AddModelError(nameof(Bill.TotalCost), "مبلغ کل باید بیشتر از صفر باشد");
            }
            if (form.InsuranceCoverageAmount < 0 || patientPays < 0)
            {
                ModelState.AddModelError(nameof(Bill.InsuranceCoverageAmount), "سهم بیمه باید بین صفر و مبلغ کل باشد");
            }
            else if (patientPays < paid)
            {
                ModelState.AddModelError(nameof(Bill.TotalCost), "سهم بیمار نمی‌تواند کمتر از مبلغ پرداخت شده باشد");
            }
            if (isCancelled && paid > 0)
            {
                ModelState.AddModelError("", "ابتدا پرداخت‌ها را بازپرداخت کنید، سپس صورتحساب را لغو کنید");
            }

            // Copy only what the form edits; everything else on the record is kept.
            bill.ServiceId = form.ServiceId;
            bill.TotalCost = form.TotalCost;
            bill.InsuranceCoverageAmount = form.InsuranceCoverageAmount;
            bill.PatientPayAmount = patientPays;
            bill.DueDate = form.DueDate;
            bill.PaymentMethodId = form.PaymentMethodId;
            bill.Notes = form.Notes ?? "";

            if (ModelState.IsValid)
            {
                if (isCancelled)
                {
                    bill.BillStatusId = BillingStatus.Cancelled;
                    bill.IsPaid = false;
                }
                else
                {
                    if (bill.BillStatusId == BillingStatus.Cancelled)
                    {
                        bill.BillStatusId = BillingStatus.Pending;
                    }
                    BillingService.ApplyPaymentStatus(bill);
                }
                bill.UpdatedAt = DateTime.UtcNow;
                bill.UpdatedBy = GetCurrentUserId();
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "صورتحساب با موفقیت ویرایش شد";
                return RedirectToAction(nameof(Details), new { id });
            }

            await PrepareCreateViewData(bill.PatientId);
            return View(bill);
        }

        private Task<Bill?> LoadForEdit(long id) =>
            _context.Bills
                .Include(b => b.Patient)
                .Include(b => b.BillPayments)
                .FirstOrDefaultAsync(b => b.Id == id);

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
                .Include(b => b.BillPayments)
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
                await _billingService.UpdateBillStatus(id, GetCurrentUserId());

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
                ViewBag.Bills = await _context.Bills
                    .Include(b => b.BillStatus)
                    .Include(b => b.BillPayments)
                    .Where(b => b.PatientId == patientId)
                    .OrderByDescending(b => b.CreatedAt)
                    .ToListAsync();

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
