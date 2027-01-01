using RoyaClinic.DAL.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace RoyaClinic.Website.Services
{
    public class BillingService
    {
        private readonly ClinicDataContext _context;
        private readonly ILogger<BillingService> _logger;
        private readonly AuditService _auditService;

        public BillingService(ClinicDataContext context, ILogger<BillingService> logger, AuditService auditService)
        {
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
                    .FirstOrDefaultAsync(b => b.AppointmentId == appointmentId);

                if (existingBill != null)
                    throw new InvalidOperationException("Bill already exists for this appointment");

                var serviceCost = appointment.Service?.Price ?? 0;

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
                    throw new InvalidOperationException("Visit must be completed before generating bill");

                // Check if bill already exists
                var existingBill = await _context.Bills
                    .FirstOrDefaultAsync(b => b.VisitId == visitId);

                if (existingBill != null)
                    throw new InvalidOperationException("Bill already exists for this visit");

                // Calculate total cost from all services in the visit
                var totalCost = visit.PatientVisitServices.Sum(pvs => pvs.Service?.Price ?? 0);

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
        public async Task<BillPayment?> RecordPayment(long billId, decimal paymentAmount, int? paymentMethodId, int? bankAccountId, long createdBy)
        {
            try
            {
                var bill = await _context.Bills.FindAsync(billId);
                if (bill == null)
                    throw new ArgumentException("Bill not found");

                var outstandingBalance = await CalculateOutstandingBalance(billId);
                if (paymentAmount > outstandingBalance)
                    throw new InvalidOperationException("Payment amount exceeds outstanding balance");

                var payment = new BillPayment
                {
                    BillId = billId,
                    PaymentId = await GetNextPaymentId(billId),
                    TotalPaid = paymentAmount,
                    PaidAt = DateTime.UtcNow,
                    BankAccountId = bankAccountId,
                    CreatedBy = createdBy,
                    CreatedAt = DateTime.UtcNow
                };

                _context.BillPayments.Add(payment);

                // Update bill status
                var newOutstandingBalance = outstandingBalance - paymentAmount;
                if (newOutstandingBalance <= 0)
                {
                    bill.IsPaid = true;
                    bill.BillStatusId = 4; // Paid
                }
                else
                {
                    bill.BillStatusId = 3; // Partial
                }

                bill.UpdatedBy = createdBy;
                bill.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                // Audit log: Payment recorded
                await _auditService.LogEntityChange("BillPayment", $"{payment.PaymentId}{payment.BillId}", "Create",
                    null, $"Payment of {paymentAmount} recorded for bill {billId}", "BillPayments");

                // Audit log: Bill status updated
                await _auditService.LogEntityChange("Bill", bill.Id.ToString(), "Update",
                    $"IsPaid: {bill.IsPaid}, StatusId: {bill.BillStatusId}",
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
        /// Gets the next payment ID for a bill
        /// </summary>
        private async Task<int> GetNextPaymentId(long billId)
        {
            var maxPaymentId = await _context.BillPayments
                .Where(bp => bp.BillId == billId)
                .MaxAsync(bp => (int?)bp.PaymentId) ?? 0;

            return maxPaymentId + 1;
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

                var totalPaid = bill.BillPayments.Sum(bp => bp.TotalPaid);
                var outstandingBalance = bill.PatientPayAmount - totalPaid;

                int newStatusId;
                if (outstandingBalance <= 0)
                {
                    newStatusId = 4; // Paid
                    bill.IsPaid = true;
                }
                else if (totalPaid > 0)
                {
                    newStatusId = 3; // Partial
                }
                else if (bill.DueDate < DateTime.UtcNow)
                {
                    newStatusId = 7; // Overdue
                }
                else
                {
                    newStatusId = 1; // Pending
                }

                if (bill.BillStatusId != newStatusId)
                {
                    var oldStatusId = bill.BillStatusId;
                    bill.BillStatusId = newStatusId;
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
