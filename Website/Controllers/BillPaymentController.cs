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
    public class BillPaymentController : Controller
    {
        private readonly ClinicDataContext _context;
        private readonly BillingService _billingService;
        private readonly ILogger<BillPaymentController> _logger;

        public BillPaymentController(ClinicDataContext context, BillingService billingService, ILogger<BillPaymentController> logger)
        {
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

                if (bill.IsPaid)
                {
                    TempData["ErrorMessage"] = "صورتحساب کاملاً پرداخت شده است";
                    return RedirectToAction("Details", "Bill", new { id = billId });
                }

                var outstandingBalance = await _billingService.CalculateOutstandingBalance(billId);

                ViewBag.Bill = bill;
                ViewBag.OutstandingBalance = outstandingBalance;

                ViewBag.PaymentMethods = await _context.PaymentMethods
                    .Where(pm => pm.IsActive)
                    .OrderBy(pm => pm.MethodName)
                    .Select(pm => new SelectListItem
                    {
                        Value = pm.PaymentMethodId.ToString(),
                        Text = pm.MethodName
                    })
                    .ToListAsync();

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
        public async Task<IActionResult> Create(long billId, decimal paymentAmount, int? paymentMethodId, int? bankAccountId, string? notes)
        {
            try
            {
                // Validate payment amount
                var isValidAmount = await _billingService.ValidatePaymentAmount(billId, paymentAmount);
                if (!isValidAmount)
                {
                    ModelState.AddModelError("paymentAmount", "مبلغ پرداخت نمی‌تواند بیش از مبلغ بدهی باشد");
                }

                if (ModelState.IsValid)
                {
                    var currentUserId = 1; // TODO: Get from authentication context
                    var payment = await _billingService.RecordPayment(billId, paymentAmount, paymentMethodId, bankAccountId, currentUserId);

                    if (payment != null)
                    {
                        TempData["SuccessMessage"] = $"پرداخت به مبلغ {paymentAmount:C} با موفقیت ثبت شد";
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
                    .Include(bp => bp.Bill)
                    .ThenInclude(b => b.PaymentMethod)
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
                    .Include(bp => bp.PaymentMethod)
                    .FirstOrDefaultAsync(bp => bp.BillId == paymentId && bp.PaymentId == sequenceId);

                if (payment == null)
                {
                    TempData["ErrorMessage"] = "پرداخت یافت نشد";
                    return RedirectToAction("Index", "Bill");
                }

                // Check if refund is possible (e.g., not already refunded, within time limit)
                var daysSincePayment = (DateTime.UtcNow - payment.PaidAt).TotalDays;
                if (daysSincePayment > 30) // 30-day refund policy
                {
                    TempData["ErrorMessage"] = "مهلت بازپرداخت گذشته است (حداکثر 30 روز)";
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
                var payment = await _context.BillPayments
                    .Include(bp => bp.Bill)
                    .FirstOrDefaultAsync(bp => bp.BillId == paymentId && bp.PaymentId == sequenceId);

                if (payment == null)
                {
                    TempData["ErrorMessage"] = "پرداخت یافت نشد";
                    return RedirectToAction("Index", "Bill");
                }

                // Check if bill is already fully refunded or if this is a duplicate
                var originalBill = payment.Bill;
                if (originalBill.IsPaid && originalBill.BillPayments.Where(bp => bp.PaymentId > payment.PaymentId).Any(bp => bp.TotalPaid < 0))
                {
                    TempData["ErrorMessage"] = "این پرداخت قبلاً بازپرداخت شده است";
                    return RedirectToAction("Details", new { paymentId = paymentId, sequenceId = sequenceId });
                }

                // Create refund payment record (negative amount)
                var refundPayment = new BillPayment
                {
                    BillId = payment.BillId,
                    PaymentId = await GetNextPaymentId(payment.BillId),
                    TotalPaid = -payment.TotalPaid, // Negative amount for refund
                    PaidAt = DateTime.UtcNow,
                    CreatedBy = 1, // TODO: Get from authentication context
                    CreatedAt = DateTime.UtcNow
                };

                _context.BillPayments.Add(refundPayment);

                // Update bill status
                await _billingService.UpdateBillStatus(payment.BillId, 1); // TODO: Get current user

                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"بازپرداخت به مبلغ {payment.TotalPaid:C} با موفقیت ثبت شد";
                return RedirectToAction("History", new { billId = paymentId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error processing refund for payment {paymentId}/{sequenceId}");
                TempData["ErrorMessage"] = "خطا در ثبت بازپرداخت";
                return RedirectToAction("Refund", new { paymentId = paymentId, sequenceId = sequenceId });
            }
        }

        // POST: BillPayment/PrintReceipt/5/1
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PrintReceipt(long paymentId, int sequenceId)
        {
            try
            {
                // Update print status if needed
                var payment = await _context.BillPayments.FindAsync(paymentId, sequenceId);
                if (payment != null)
                {
                    // You could add a PrintedAt field to BillPayment model if needed
                    // payment.PrintedAt = DateTime.UtcNow;
                    // await _context.SaveChangesAsync();
                }

                return RedirectToAction("Receipt", new { paymentId = paymentId, sequenceId = sequenceId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error printing receipt for payment {paymentId}/{sequenceId}");
                TempData["ErrorMessage"] = "خطا در چاپ رسید";
                return RedirectToAction("Receipt", new { paymentId = paymentId, sequenceId = sequenceId });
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
                var reportDate = date ?? DateTime.Today;

                var payments = await _context.BillPayments
                    .Include(bp => bp.Bill)
                    .ThenInclude(b => b.Patient)
                    .Include(bp => bp.PaymentMethod)
                    .Where(bp => bp.PaidAt.Date == reportDate.Date)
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

        private async Task<int> GetNextPaymentId(long billId)
        {
            var maxPaymentId = await _context.BillPayments
                .Where(bp => bp.BillId == billId)
                .MaxAsync(bp => (int?)bp.PaymentId) ?? 0;

            return maxPaymentId + 1;
        }
    }
}
