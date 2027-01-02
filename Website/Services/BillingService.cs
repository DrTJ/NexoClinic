using RoyaClinic.DAL.Models;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.Website.Helpers;
using System.Text.Json;

namespace RoyaClinic.Website.Services
{
    public class BillingService
    {
        private readonly ClinicDataContext _context;
        private readonly ILogger<BillingService> _logger;
        private readonly AuditService _auditService;
        private readonly PriceService _prices;

        public BillingService(ClinicDataContext context, ILogger<BillingService> logger, AuditService auditService, PriceService prices)
        {
            _prices = prices;
            _context = context;
            _logger = logger;
            _auditService = auditService;
        }

        /// <summary>
        /// Calculates insurance coverage amount based on patient's insurance and service
        /// </summary>
        public async Task<decimal> CalculateInsuranceCoverage(long patientId, long? serviceId, decimal totalCost)
        {
            try
            {
                var patient = await _context.Patients
                    .Include(p => p.Insurance)
                    .Include(p => p.ComplementaryInsurance)
                    .FirstOrDefaultAsync(p => p.PatientId == patientId && !p.IsDeleted);

                if (patient?.Insurance == null)
                    return 0;

                // Basic insurance calculation - this should be enhanced based on your specific insurance rules
                var insuranceCoveragePercentage = patient.Insurance.InsuranceTypeId == 1 ? 0.70m : // Basic insurance
                                                       patient.Insurance.InsuranceTypeId == 2 ? 0.90m : // Supplementary
                                                       0.50m; // Default

                // Apply service-specific coverage if available
                if (serviceId.HasValue)
                {
                    var service = await _context.Services.FindAsync(serviceId.Value);
                    if (service != null)
                    {
                        // You can add service-specific coverage rules here
                        // For example, some services might have different coverage percentages
                    }
                }

                var coverageAmount = totalCost * insuranceCoveragePercentage;

                // Cap coverage at total cost
                return Math.Min(coverageAmount, totalCost);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error calculating insurance coverage for patient {patientId}");
                return 0;
            }
        }

        /// <summary>
        /// Generates a bill from a completed appointment
        /// </summary>
        public async Task<Bill?> GenerateBillFromAppointment(long appointmentId, long createdBy)
        {
            try
            {
                var appointment = await _context.Appointments
                    .Include(a => a.Patient)
                    .Include(a => a.Service)
                    .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId);

                if (appointment == null)
                    throw new ArgumentException("Appointment not found");

                if (appointment.AppointmentStatusId != 2) // Not completed
                    throw new InvalidOperationException("Appointment must be completed before generating bill");

                // Check if bill already exists
                var existingBill = await _context.Bills
                    .FirstOrDefaultAsync(b => b.AppointmentId == appointmentId || b.Visit!.AppointmentId == appointmentId);

                if (existingBill != null)
                    throw new InvalidOperationException("برای این نوبت قبلاً صورتحساب صادر شده است");

                var serviceCost = (await _prices.Load(appointment.PatientId))
                    .Get(appointment.Service, appointment.PatientId, appointment.ClinicBranchId);

                // Calculate insurance coverage
                var insuranceCoverage = await CalculateInsuranceCoverage(
                    appointment.PatientId,
                    appointment.ServiceId,
                    serviceCost);

                var patientPayAmount = serviceCost - insuranceCoverage;

                var bill = new Bill
                {
                    PatientId = appointment.PatientId,
                    ServiceId = appointment.ServiceId,
                    AppointmentId = appointmentId,
                    ClinicBranchId = appointment.ClinicBranchId,
                    WorkflowSource = "Appointment",
                    TotalCost = serviceCost,
                    InsuranceCoverageAmount = insuranceCoverage,
                    PatientPayAmount = patientPayAmount,
                    BillNumber = await GenerateBillNumber(),
                    BillStatusId = 1, // Pending
                    DueDate = DateTime.UtcNow.AddDays(30), // 30 days payment term
                    Notes = $"Bill generated from appointment on {appointment.StartTime:yyyy-MM-dd}",
                    IsPaid = false,
                    GeneratedBy = createdBy,
                    GeneratedAt = DateTime.UtcNow,
                    CreatedBy = createdBy,
                    CreatedAt = DateTime.UtcNow
                };

                // A free service needs no payment.
                ApplyPaymentStatus(bill);
                _context.Bills.Add(bill);
                await _context.SaveChangesAsync();

                // Audit log: Bill created from appointment
                await _auditService.LogEntityChange("Bill", bill.Id.ToString(), "Create",
                    null, $"Bill created from appointment {appointment.AppointmentId}", "Bills");

                // Update appointment to link to bill
                // appointment.BillId = bill.Id;
                await _context.SaveChangesAsync();

                // Audit log: Appointment linked to bill
                await _auditService.LogEntityChange("Appointment", appointment.AppointmentId.ToString(), "Update",
                    $"BillId: null", $"BillId: {bill.Id}", "Appointments");

                _logger.LogInformation($"Bill {bill.BillNumber} generated for appointment {appointmentId}");
                return bill;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error generating bill from appointment {appointmentId}");
                throw;
            }
        }

        /// <summary>
        /// Generates a bill from a completed visit
        /// </summary>
        public async Task<Bill?> GenerateBillFromVisit(long visitId, long createdBy)
        {
            try
            {
                var visit = await _context.Visits
                    .Include(v => v.Patient)
                    .Include(v => v.PatientVisitServices)
                    .ThenInclude(pvs => pvs.Service)
                    .FirstOrDefaultAsync(v => v.VisitId == visitId);

                if (visit == null)
                    throw new ArgumentException("Visit not found");

                if (visit.VisitStatus != "Completed")
                    throw new InvalidOperationException("اول ویزیت را تکمیل کنید");

                // Check if bill already exists
                var existingBill = await _context.Bills
                    .FirstOrDefaultAsync(b => b.VisitId == visitId || (visit.AppointmentId != null && b.AppointmentId == visit.AppointmentId));

                if (existingBill != null)
                    throw new InvalidOperationException("برای این ویزیت یا نوبت آن قبلاً صورتحساب صادر شده است");

                // Calculate total cost from all services in the visit
                var totalCost = (await _prices.Load(visit.PatientId)).Total(visit);

                // Calculate insurance coverage (simplified - you might want to calculate per service)
                var insuranceCoverage = await CalculateInsuranceCoverage(
                    visit.PatientId,
                    null, // Will be calculated as average across services
                    totalCost);

                var patientPayAmount = totalCost - insuranceCoverage;

                var bill = new Bill
                {
                    PatientId = visit.PatientId,
                    VisitId = visitId,
                    ClinicBranchId = visit.ClinicBranchId,
                    WorkflowSource = "Visit",
                    TotalCost = totalCost,
                    InsuranceCoverageAmount = insuranceCoverage,
                    PatientPayAmount = patientPayAmount,
                    BillNumber = await GenerateBillNumber(),
                    BillStatusId = 1, // Pending
                    DueDate = DateTime.UtcNow.AddDays(30),
                    Notes = $"Bill generated from visit on {visit.VisitDateTime:yyyy-MM-dd}",
                    IsPaid = false,
                    GeneratedBy = createdBy,
                    GeneratedAt = DateTime.UtcNow,
                    CreatedBy = createdBy,
                    CreatedAt = DateTime.UtcNow
                };

                // A free service needs no payment.
                ApplyPaymentStatus(bill);
                _context.Bills.Add(bill);
                await _context.SaveChangesAsync();

                // Audit log: Bill created from visit
                await _auditService.LogEntityChange("Bill", bill.Id.ToString(), "Create",
                    null, $"Bill created from visit {visit.VisitId}", "Bills");

                // Update visit to link to bill
                // visit.BillId = bill.Id;
                await _context.SaveChangesAsync();

                // Audit log: Visit linked to bill
                await _auditService.LogEntityChange("Visit", visit.VisitId.ToString(), "Update",
                    $"BillId: null", $"BillId: {bill.Id}", "Visits");

                _logger.LogInformation($"Bill {bill.BillNumber} generated for visit {visitId}");
                return bill;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error generating bill from visit {visitId}");
                throw;
            }
        }

        /// <summary>
        /// Calculates outstanding balance for a bill
        /// </summary>
        public async Task<decimal> CalculateOutstandingBalance(long billId)
        {
            try
            {
                var bill = await _context.Bills
                    .Include(b => b.BillPayments)
                    .FirstOrDefaultAsync(b => b.Id == billId);

                if (bill == null)
                    return 0;

                var totalPaid = bill.BillPayments.Sum(bp => bp.TotalPaid);
                return bill.PatientPayAmount - totalPaid;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error calculating outstanding balance for bill {billId}");
                return 0;
            }
        }

        /// <summary>
        /// Validates payment amount against outstanding balance
        /// </summary>
        public async Task<bool> ValidatePaymentAmount(long billId, decimal paymentAmount)
        {
            if (paymentAmount <= 0)
                return false;

            var outstandingBalance = await CalculateOutstandingBalance(billId);
            return paymentAmount <= outstandingBalance;
        }

        /// <summary>
        /// Records a payment for a bill
        /// </summary>
        public async Task<BillPayment?> RecordPayment(long billId, decimal paymentAmount, int? paymentMethodId, int? bankAccountId, long createdBy, string? referenceNumber = null)
        {
            try
            {
                if (paymentAmount <= 0)
                    throw new InvalidOperationException("Payment amount must be greater than zero");

                // Read the bill and its payments together: the balance check and the next payment
                // number come from the same snapshot, so two simultaneous payments collide on the
                // primary key instead of both being accepted.
                var bill = await _context.Bills
                    .Include(b => b.BillPayments)
                    .FirstOrDefaultAsync(b => b.Id == billId);
                if (bill == null)
                    throw new ArgumentException("Bill not found");

                if (bill.BillStatusId == BillingStatus.Cancelled)
                    throw new InvalidOperationException("A cancelled bill cannot be paid");

                var wasPaid = bill.IsPaid;
                var oldStatusId = bill.BillStatusId;
                var outstandingBalance = bill.PatientPayAmount - bill.BillPayments.Sum(bp => bp.TotalPaid);
                if (paymentAmount > outstandingBalance)
                    throw new InvalidOperationException("Payment amount exceeds outstanding balance");

                var payment = new BillPayment
                {
                    BillId = billId,
                    PaymentId = NextPaymentId(bill),
                    TotalPaid = paymentAmount,
                    PaidAt = DateTime.UtcNow,
                    PaymentMethodId = paymentMethodId,
                    ReferenceNumber = referenceNumber ?? "",
                    BankAccountId = bankAccountId,
                    CreatedBy = createdBy,
                    CreatedAt = DateTime.UtcNow
                };

                bill.BillPayments.Add(payment);
                ApplyPaymentStatus(bill);
                bill.UpdatedBy = createdBy;
                bill.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                // Audit log: Payment recorded
                await _auditService.LogEntityChange("BillPayment", $"{payment.PaymentId}{payment.BillId}", "Create",
                    null, $"Payment of {paymentAmount} recorded for bill {billId}", "BillPayments");

                // Audit log: Bill status updated
                await _auditService.LogEntityChange("Bill", bill.Id.ToString(), "Update",
                    $"IsPaid: {wasPaid}, StatusId: {oldStatusId}",
                    $"IsPaid: {bill.IsPaid}, StatusId: {bill.BillStatusId}", "Bills");

                _logger.LogInformation($"Payment of {paymentAmount} recorded for bill {billId}");
                return payment;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error recording payment for bill {billId}");
                throw;
            }
        }

        /// <summary>
        /// Refunds one payment in full by recording an equal negative payment.
        /// A payment can be refunded once, within 30 days.
        /// </summary>
        public async Task<BillPayment> RefundPayment(long billId, int paymentId, string? reason, long createdBy)
        {
            // One snapshot for the checks and the next payment number (see RecordPayment).
            var bill = await _context.Bills
                .Include(b => b.BillPayments)
                .FirstOrDefaultAsync(b => b.Id == billId)
                ?? throw new ArgumentException("Bill not found");

            var payment = bill.BillPayments.FirstOrDefault(bp => bp.PaymentId == paymentId)
                ?? throw new ArgumentException("Payment not found");

            if (payment.TotalPaid <= 0)
                throw new InvalidOperationException("A refund cannot itself be refunded");

            if ((DateTime.UtcNow - payment.PaidAt).TotalDays > RefundWindowDays)
                throw new InvalidOperationException("The refund period has expired");

            // The reference links a refund to the payment it reverses.
            var reference = $"{RefundReferencePrefix}{paymentId}";
            if (bill.BillPayments.Any(bp => bp.TotalPaid < 0 && bp.ReferenceNumber == reference))
                throw new InvalidOperationException("This payment has already been refunded");

            // Refunds recorded before references existed cannot be matched to a payment,
            // so never let refunds add up to more than was paid.
            if (bill.BillPayments.Sum(bp => bp.TotalPaid) < payment.TotalPaid)
                throw new InvalidOperationException("The refund exceeds the amount still paid on this bill");

            var refund = new BillPayment
            {
                BillId = billId,
                PaymentId = NextPaymentId(bill),
                TotalPaid = -payment.TotalPaid,
                PaidAt = DateTime.UtcNow,
                PaymentMethodId = payment.PaymentMethodId,
                BankAccountId = payment.BankAccountId,
                ReferenceNumber = reference,
                CreatedBy = createdBy,
                CreatedAt = DateTime.UtcNow
            };

            bill.BillPayments.Add(refund);
            ApplyPaymentStatus(bill);
            bill.UpdatedBy = createdBy;
            bill.UpdatedAt = DateTime.UtcNow;

            // The refund and the new bill status are saved together or not at all.
            await _context.SaveChangesAsync();

            await _auditService.LogEntityChange("BillPayment", $"{refund.PaymentId}{refund.BillId}", "Refund",
                null, $"Payment {paymentId} of {payment.TotalPaid} refunded for bill {billId}. Reason: {reason}", "BillPayments");

            return refund;
        }

        private const int RefundWindowDays = 30;
        private const string RefundReferencePrefix = "REFUND-";

        private static int NextPaymentId(Bill bill) =>
            bill.BillPayments.Select(bp => bp.PaymentId).DefaultIfEmpty(0).Max() + 1;

        /// <summary>
        /// Whether a payment on this bill can still be refunded.
        /// </summary>
        public static bool CanRefund(Bill bill, BillPayment payment) =>
            payment.TotalPaid > 0
            && (DateTime.UtcNow - payment.PaidAt).TotalDays <= RefundWindowDays
            && !bill.BillPayments.Any(bp => bp.TotalPaid < 0 && bp.ReferenceNumber == $"{RefundReferencePrefix}{payment.PaymentId}")
            && bill.BillPayments.Sum(bp => bp.TotalPaid) >= payment.TotalPaid;

        /// <summary>
        /// Sets the paid flag and status from the payments on the bill.
        /// </summary>
        public static void ApplyPaymentStatus(Bill bill)
        {
            // Cancelling is a decision, not a payment state, so it is never recalculated away.
            if (bill.BillStatusId == BillingStatus.Cancelled)
                return;

            var totalPaid = bill.BillPayments.Sum(bp => bp.TotalPaid);
            bill.IsPaid = bill.PatientPayAmount - totalPaid <= 0;

            if (bill.IsPaid)
                bill.BillStatusId = BillingStatus.Paid;
            else if (totalPaid > 0)
                bill.BillStatusId = BillingStatus.Partial;
            else if (bill.BillPayments.Any(bp => bp.TotalPaid < 0))
                bill.BillStatusId = BillingStatus.Refunded;
            else if (bill.DueDate < DateTime.UtcNow)
                bill.BillStatusId = BillingStatus.Overdue;
            else if (bill.BillStatusId != BillingStatus.Sent)
                bill.BillStatusId = BillingStatus.Pending;
        }

        /// <summary>
        /// Generates a unique bill number
        /// </summary>
        public async Task<string> GenerateBillNumber()
        {
            var datePart = DateTime.UtcNow.ToString("yyyyMMdd");
            var sequence = await GetNextBillSequence();
            return $"BILL-{datePart}-{sequence:D4}";
        }

        /// <summary>
        /// Gets the next bill sequence number for today
        /// </summary>
        private async Task<int> GetNextBillSequence()
        {
            var today = DateTime.UtcNow.Date;
            var todayBills = await _context.Bills
                .Where(b => b.CreatedAt >= today && b.CreatedAt < today.AddDays(1))
                .CountAsync();

            return todayBills + 1;
        }

        /// <summary>
        /// Updates bill status based on payments
        /// </summary>
        public async Task UpdateBillStatus(long billId, long updatedBy)
        {
            try
            {
                var bill = await _context.Bills
                    .Include(b => b.BillPayments)
                    .FirstOrDefaultAsync(b => b.Id == billId);

                if (bill == null)
                    return;

                var oldStatusId = bill.BillStatusId;
                var wasPaid = bill.IsPaid;
                ApplyPaymentStatus(bill);
                var newStatusId = bill.BillStatusId;

                if (oldStatusId != newStatusId || wasPaid != bill.IsPaid)
                {
                    bill.UpdatedBy = updatedBy;
                    bill.UpdatedAt = DateTime.UtcNow;
                    await _context.SaveChangesAsync();

                    // Audit log: Bill status updated
                    await _auditService.LogEntityChange("Bill", bill.Id.ToString(), "Update",
                        $"StatusId: {oldStatusId}", $"StatusId: {newStatusId}", "Bills");

                    _logger.LogInformation($"Bill {billId} status updated to {newStatusId}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error updating bill status for bill {billId}");
            }
        }

        /// <summary>
        /// Gets bill summary for a patient
        /// </summary>
        public async Task<BillSummary> GetBillSummary(long patientId)
        {
            try
            {
                var bills = await _context.Bills
                    .Where(b => b.PatientId == patientId)
                    .Include(b => b.BillPayments)
                    .ToListAsync();

                var totalBilled = bills.Sum(b => b.TotalCost);
                var totalPaid = bills.Sum(b => b.BillPayments.Sum(bp => bp.TotalPaid));
                var outstandingBalance = bills.Sum(b => b.PatientPayAmount - b.BillPayments.Sum(bp => bp.TotalPaid));

                return new BillSummary
                {
                    TotalBilled = totalBilled,
                    TotalPaid = totalPaid,
                    OutstandingBalance = outstandingBalance,
                    BillsCount = bills.Count,
                    PaidBillsCount = bills.Count(b => b.IsPaid),
                    OverdueBillsCount = bills.Count(b => !b.IsPaid && b.DueDate < DateTime.UtcNow)
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error getting bill summary for patient {patientId}");
                return new BillSummary();
            }
        }
    }

    public class BillSummary
    {
        public decimal TotalBilled { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal OutstandingBalance { get; set; }
        public int BillsCount { get; set; }
        public int PaidBillsCount { get; set; }
        public int OverdueBillsCount { get; set; }
    }
}
