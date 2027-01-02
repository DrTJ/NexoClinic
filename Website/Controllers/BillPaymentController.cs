using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Helpers;
using RoyaClinic.Website.Authorization;

namespace RoyaClinic.Website.Controllers
{
    [Authorize(Policy = AuthorizationConstants.ReceptionistOrAdminPolicy)]
    public class BillPaymentController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly BillingService _billingService;
        private readonly ILogger<BillPaymentController> _logger;

        private readonly MoneyService _money;

        public BillPaymentController(ClinicDataContext context, BillingService billingService, ILogger<BillPaymentController> logger, MoneyService money)
        {
            _money = money;
            _context = context;
            _billingService = billingService;
            _logger = logger;
        }

        // GET: BillPayment/Create/5 (for bill with id 5)
        public async Task<IActionResult> Create(long billId)
        {
            try
            {
                var bill = await _context.Bills
                    .Include(b => b.Patient)
                    .Include(b => b.BillStatus)
                    .FirstOrDefaultAsync(b => b.Id == billId);

                if (bill == null)
                {
                    TempData["ErrorMessage"] = "صورتحساب یافت نشد";
                    return RedirectToAction("Index", "Bill");
                }

                if (bill.IsPaid || bill.BillStatusId == BillingStatus.Cancelled)
                {
                    TempData["ErrorMessage"] = "این صورتحساب پرداخت شده یا لغو شده است";
                    return RedirectToAction("Details", "Bill", new { id = billId });
                }

                var outstandingBalance = await _billingService.CalculateOutstandingBalance(billId);

                ViewBag.Bill = bill;
                ViewBag.OutstandingBalance = outstandingBalance;

                ViewBag.PaymentMethods = (await _context.PaymentMethods
                        .Where(pm => pm.IsActive)
                        .OrderBy(pm => pm.PaymentMethodId)
                        .ToListAsync())
                    .Select(pm => new SelectListItem
                    {
                        Value = pm.PaymentMethodId.ToString(),
                        Text = BillingDisplay.Method(pm)
                    })
                    .ToList();

                ViewBag.BankAccounts = await _context.BankAccounts
                    // .Where(ba => ba.IsDeleted == false)
                    .OrderBy(ba => ba.BankAccountTitle)
                    .Select(ba => new SelectListItem
                    {
                        Value = ba.Id.ToString(),
                        Text = ba.BankAccountTitle
                    })
                    .ToListAsync();

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error preparing payment creation for bill {billId}");
                TempData["ErrorMessage"] = "خطا در آماده‌سازی پرداخت";
                return RedirectToAction("Details", "Bill", new { id = billId });
            }
        }

        // POST: BillPayment/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(long billId, decimal paymentAmount, int? paymentMethodId, int? bankAccountId, string? referenceNumber, int? currencyId)
        {
            try
            {
                // Paying the balance as shown settles it exactly, whatever was rounded on screen
                paymentAmount = _money.ToStored(
                    paymentAmount, await _billingService.CalculateOutstandingBalance(billId), currencyId);

                // Validate payment amount
                var isValidAmount = await _billingService.ValidatePaymentAmount(billId, paymentAmount);
                if (!isValidAmount)
                {
                    ModelState.AddModelError("paymentAmount", "مبلغ پرداخت نمی‌تواند بیش از مبلغ بدهی باشد");
                }

                if (ModelState.IsValid)
                {
                    var currentUserId = GetCurrentUserId();
                    var payment = await _billingService.RecordPayment(billId, paymentAmount, paymentMethodId, bankAccountId, currentUserId, referenceNumber);

                    if (payment != null)
                    {
                        TempData["SuccessMessage"] = $"پرداخت به مبلغ {_money.Format(paymentAmount)} با موفقیت ثبت شد";
                        return RedirectToAction("Receipt", new { paymentId = payment.BillId, sequenceId = payment.PaymentId });
                    }
                    else
                    {
                        TempData["ErrorMessage"] = "خطا در ثبت پرداخت";
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error creating payment for bill {billId}");
                ModelState.AddModelError("", "خطا در ثبت پرداخت");
            }

            // Reload data if validation failed
            return await Create(billId);
        }

        // GET: BillPayment/Receipt/5/1 (billId/sequenceId)
        public async Task<IActionResult> Receipt(long paymentId, int sequenceId)
        {
            try
            {
                var payment = await _context.BillPayments
                    .Include(bp => bp.Bill)
                    .ThenInclude(b => b.Patient)
                    .Include(bp => bp.PaymentMethod)
                    .Include(bp => bp.BankAccount)
                    .FirstOrDefaultAsync(bp => bp.BillId == paymentId && bp.PaymentId == sequenceId);

                if (payment == null)
                {
                    TempData["ErrorMessage"] = "پرداخت یافت نشد";
                    return RedirectToAction("Index", "Bill");
                }

                return View(payment);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error loading receipt for payment {paymentId}/{sequenceId}");
                TempData["ErrorMessage"] = "خطا در بارگذاری رسید";
                return RedirectToAction("Index", "Bill");
            }
        }

        // GET: BillPayment/History/5 (payment history for bill 5)
        public async Task<IActionResult> History(long billId)
        {
            try
            {
                var bill = await _context.Bills
                    .Include(b => b.Patient)
                    .Include(b => b.BillPayments)
                    .ThenInclude(bp => bp.PaymentMethod)
                    .Include(b => b.BillPayments)
                    .ThenInclude(bp => bp.BankAccount)
                    .FirstOrDefaultAsync(b => b.Id == billId);

                if (bill == null)
                {
                    TempData["ErrorMessage"] = "صورتحساب یافت نشد";
                    return RedirectToAction("Index", "Bill");
                }

                ViewBag.Bill = bill;
                ViewBag.TotalPaid = bill.BillPayments.Sum(bp => bp.TotalPaid);
                ViewBag.OutstandingBalance = await _billingService.CalculateOutstandingBalance(billId);

                return View(bill.BillPayments.OrderByDescending(bp => bp.PaidAt));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error loading payment history for bill {billId}");
                TempData["ErrorMessage"] = "خطا در بارگذاری تاریخچه پرداخت‌ها";
                return RedirectToAction("Details", "Bill", new { id = billId });
            }
        }

        // GET: BillPayment/Details/5/1 (payment details)
        public async Task<IActionResult> Details(long paymentId, int sequenceId)
        {
            try
            {
                var payment = await _context.BillPayments
                    .Include(bp => bp.Bill)
                    .ThenInclude(b => b.Patient)
                    .Include(bp => bp.Bill)
                    .ThenInclude(b => b.BillPayments)
                    .Include(bp => bp.PaymentMethod)
                    .Include(bp => bp.BankAccount)
                    .FirstOrDefaultAsync(bp => bp.BillId == paymentId && bp.PaymentId == sequenceId);

                if (payment == null)
                {
                    TempData["ErrorMessage"] = "پرداخت یافت نشد";
                    return RedirectToAction("Index", "Bill");
                }

                return View(payment);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error loading payment details {paymentId}/{sequenceId}");
                TempData["ErrorMessage"] = "خطا در بارگذاری جزئیات پرداخت";
                return RedirectToAction("Index", "Bill");
            }
        }

        // GET: BillPayment/Refund/5/1
        public async Task<IActionResult> Refund(long paymentId, int sequenceId)
        {
            try
            {
                var payment = await _context.BillPayments
                    .Include(bp => bp.Bill)
                    .ThenInclude(b => b.Patient)
                    .Include(bp => bp.Bill)
                    .ThenInclude(b => b.BillPayments)
                    .Include(bp => bp.PaymentMethod)
                    .FirstOrDefaultAsync(bp => bp.BillId == paymentId && bp.PaymentId == sequenceId);

                if (payment == null)
                {
                    TempData["ErrorMessage"] = "پرداخت یافت نشد";
                    return RedirectToAction("Index", "Bill");
                }

                if (!BillingService.CanRefund(payment.Bill, payment))
                {
                    TempData["ErrorMessage"] = "این پرداخت قابل بازپرداخت نیست: قبلاً بازپرداخت شده یا مهلت آن گذشته است";
                    return RedirectToAction("Details", new { paymentId = paymentId, sequenceId = sequenceId });
                }

                return View(payment);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error preparing refund for payment {paymentId}/{sequenceId}");
                TempData["ErrorMessage"] = "خطا در آماده‌سازی بازپرداخت";
                return RedirectToAction("Index", "Bill");
            }
        }

        // POST: BillPayment/Refund/5/1
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Refund(long paymentId, int sequenceId, string refundReason)
        {
            try
            {
                var refund = await _billingService.RefundPayment(paymentId, sequenceId, refundReason, GetCurrentUserId());

                TempData["SuccessMessage"] = $"بازپرداخت به مبلغ {_money.Format(-refund.TotalPaid)} با موفقیت ثبت شد";
                return RedirectToAction("History", new { billId = paymentId });
            }
            catch (InvalidOperationException ex)
            {
                // Already refunded, past the refund period, or more than was paid.
                _logger.LogWarning(ex, "Refund rejected for payment {BillId}/{PaymentId}", paymentId, sequenceId);
                TempData["ErrorMessage"] = "این پرداخت قابل بازپرداخت نیست: قبلاً بازپرداخت شده یا مهلت آن گذشته است";
                return RedirectToAction("Details", new { paymentId = paymentId, sequenceId = sequenceId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error processing refund for payment {paymentId}/{sequenceId}");
                TempData["ErrorMessage"] = "خطا در ثبت بازپرداخت";
                return RedirectToAction("Refund", new { paymentId = paymentId, sequenceId = sequenceId });
            }
        }

        // GET: BillPayment/PatientPaymentHistory/5 (all payments for patient)
        public async Task<IActionResult> PatientPaymentHistory(long patientId)
        {
            try
            {
                var patient = await _context.Patients
                    .FirstOrDefaultAsync(p => p.PatientId == patientId && !p.IsDeleted);

                if (patient == null)
                {
                    TempData["ErrorMessage"] = "بیمار یافت نشد";
                    return RedirectToAction("Index", "Patient");
                }

                var payments = await _context.BillPayments
                    .Include(bp => bp.Bill)
                    .ThenInclude(b => b.Service)
                    .Include(bp => bp.PaymentMethod)
                    .Where(bp => bp.Bill.PatientId == patientId)
                    .OrderByDescending(bp => bp.PaidAt)
                    .ToListAsync();

                ViewBag.Patient = patient;
                ViewBag.TotalPayments = payments.Sum(bp => bp.TotalPaid);
                ViewBag.Refunds = payments.Where(bp => bp.TotalPaid < 0).Sum(bp => Math.Abs(bp.TotalPaid));

                return View(payments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error loading patient payment history for patient {patientId}");
                TempData["ErrorMessage"] = "خطا در بارگذاری تاریخچه پرداخت‌های بیمار";
                return RedirectToAction("Index", "Patient");
            }
        }

        // GET: BillPayment/DailyPaymentsReport (for current day)
        public async Task<IActionResult> DailyPaymentsReport(DateTime? date = null)
        {
            try
            {
                // Payments are stored in UTC; the report covers a local calendar day.
                var reportDate = (date ?? DateTime.Today).Date;
                var dayStart = DateTime.SpecifyKind(reportDate, DateTimeKind.Local).ToUniversalTime();
                var dayEnd = DateTime.SpecifyKind(reportDate.AddDays(1), DateTimeKind.Local).ToUniversalTime();

                var payments = await _context.BillPayments
                    .Include(bp => bp.Bill)
                    .ThenInclude(b => b.Patient)
                    .Include(bp => bp.PaymentMethod)
                    .Where(bp => bp.PaidAt >= dayStart && bp.PaidAt < dayEnd)
                    .OrderBy(bp => bp.PaidAt)
                    .ToListAsync();

                ViewBag.ReportDate = reportDate;
                ViewBag.TotalPayments = payments.Sum(bp => bp.TotalPaid);
                ViewBag.PaymentCount = payments.Count(p => p.TotalPaid > 0);
                ViewBag.RefundCount = payments.Count(p => p.TotalPaid < 0);

                return View(payments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error loading daily payments report for {date}");
                TempData["ErrorMessage"] = "خطا در بارگذاری گزارش پرداخت‌های روزانه";
                return RedirectToAction("Index", "Bill");
            }
        }

        private long GetCurrentUserId() =>
            long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new InvalidOperationException("The signed-in user has no ID."));
    }
}
