using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using System;
using System.Threading.Tasks;

namespace RoyaClinic.Website.Services
{
    public class WorkflowService
    {
        private readonly ClinicDataContext _context;
        private readonly VisitService _visitService;
        private readonly BillingService _billingService;
        private readonly PriceService _prices;

        public WorkflowService(ClinicDataContext context, VisitService visitService, BillingService billingService, PriceService prices)
        {
            _prices = prices;
            _context = context;
            _visitService = visitService;
            _billingService = billingService;
        }

        /// <summary>
        /// Converts a completed appointment to a visit
        /// </summary>
        /// <param name="appointmentId">The appointment ID</param>
        /// <param name="createdBy">User ID performing the action</param>
        /// <returns>Workflow result with visit information</returns>
        public async Task<WorkflowResult<VisitResult>> ConvertAppointmentToVisit(long appointmentId, long createdBy)
        {
            var result = new WorkflowResult<VisitResult>();

            try
            {
                // Validate appointment can be converted to visit
                var validation = await ValidateAppointmentForVisit(appointmentId);
                if (!validation.IsValid)
                {
                    result.IsSuccess = false;
                    result.ErrorMessage = validation.ErrorMessage;
                    return result;
                }

                // Create visit from appointment
                var visit = await _visitService.CreateVisitFromAppointment(appointmentId, createdBy);

                result.IsSuccess = true;
                result.Message = $"ویزیت {visit.VisitId} با موفقیت از نوبت ایجاد شد.";
                result.Data = new VisitResult
                {
                    VisitId = visit.VisitId,
                    AppointmentId = appointmentId,
                    PatientId = visit.PatientId
                };

                return result;
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.ErrorMessage = $"خطا در ایجاد ویزیت: {ex.Message}";
                return result;
            }
        }

        /// <summary>
        /// Generates a bill from an appointment
        /// </summary>
        /// <param name="appointmentId">The appointment ID</param>
        /// <param name="createdBy">User ID performing the action</param>
        /// <returns>Workflow result with bill information</returns>
        public async Task<WorkflowResult<BillResult>> GenerateBillFromAppointment(long appointmentId, long createdBy)
        {
            var result = new WorkflowResult<BillResult>();

            try
            {
                // Check if appointment has a completed visit first
                var appointment = await _context.Appointments
                    .Include(a => a.Visit)
                    .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId);

                if (appointment == null)
                {
                    result.IsSuccess = false;
                    result.ErrorMessage = "نوبت یافت نشد.";
                    return result;
                }

#warning Fix Appointment Visit relationship
                // // If appointment has a visit, generate bill from visit instead
                // if (appointment.Visits != null)
                // {
                //     return await GenerateBillFromVisit(appointment.Visits.VisitId, createdBy);
                // }

                // Generate bill directly from appointment
                var bill = await _billingService.GenerateBillFromAppointment(appointmentId, createdBy);

                result.IsSuccess = true;
                result.Message = $"فاکتور {bill.BillNumber} با موفقیت از نوبت ایجاد شد.";
                result.Data = new BillResult
                {
                    BillId = bill.Id,
                    BillNumber = bill.BillNumber,
                    AppointmentId = appointmentId,
                    TotalCost = bill.TotalCost
                };

                return result;
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.ErrorMessage = $"خطا در ایجاد فاکتور: {ex.Message}";
                return result;
            }
        }

        /// <summary>
        /// Generates a bill from a visit
        /// </summary>
        /// <param name="visitId">The visit ID</param>
        /// <param name="createdBy">User ID performing the action</param>
        /// <returns>Workflow result with bill information</returns>
        public async Task<WorkflowResult<BillResult>> GenerateBillFromVisit(long visitId, long createdBy)
        {
            var result = new WorkflowResult<BillResult>();

            try
            {
                // Check if bill already exists for this visit
                var existingBill = await _context.Bills
                    .FirstOrDefaultAsync(b => b.VisitId == visitId);

                if (existingBill != null)
                {
                    result.IsSuccess = false;
                    result.ErrorMessage = $"فاکتور {existingBill.BillNumber} قبلاً برای این ویزیت ایجاد شده است.";
                    return result;
                }

                // Generate bill from visit
                var bill = await _billingService.GenerateBillFromVisit(visitId, createdBy);

                result.IsSuccess = true;
                result.Message = $"فاکتور {bill.BillNumber} با موفقیت از ویزیت ایجاد شد.";
                result.Data = new BillResult
                {
                    BillId = bill.Id,
                    BillNumber = bill.BillNumber,
                    VisitId = visitId,
                    TotalCost = bill.TotalCost
                };

                return result;
            }
            catch (Exception ex)
            {
                result.IsSuccess = false;
                result.ErrorMessage = $"خطا در ایجاد فاکتور: {ex.Message}";
                return result;
            }
        }

        /// <summary>
        /// Validates if an appointment can be converted to a visit
        /// </summary>
        /// <param name="appointmentId">The appointment ID</param>
        /// <returns>Validation result</returns>
        public async Task<ValidationResult> ValidateAppointmentForVisit(long appointmentId)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Visit)
                .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId);

            if (appointment == null)
            {
                return new ValidationResult { IsValid = false, ErrorMessage = "نوبت یافت نشد." };
            }

            if (appointment.AppointmentStatusId != Controllers.AppointmentStatus.Completed_2)
            {
                return new ValidationResult { IsValid = false, ErrorMessage = "فقط نوبت‌های تکمیل شده می‌توانند به ویزیت تبدیل شوند." };
            }

            if (appointment.Visit != null)
            {
                return new ValidationResult { IsValid = false, ErrorMessage = "ویزیت قبلاً برای این نوبت ایجاد شده است." };
            }

            return new ValidationResult { IsValid = true };
        }

        /// <summary>
        /// Validates if a visit can have a bill generated
        /// </summary>
        /// <param name="visitId">The visit ID</param>
        /// <returns>Validation result</returns>
        public async Task<ValidationResult> ValidateVisitForBill(long visitId)
        {
            var visit = await _context.Visits
                .Include(v => v.PatientVisitServices)
                .Include(v => v.Bills)
                .FirstOrDefaultAsync(v => v.VisitId == visitId);

            if (visit == null)
            {
                return new ValidationResult { IsValid = false, ErrorMessage = "ویزیت یافت نشد." };
            }

            if (!visit.PatientVisitServices.Any())
            {
                return new ValidationResult { IsValid = false, ErrorMessage = "هیچ خدمتی برای این ویزیت ثبت نشده است." };
            }

            if (visit.Bills != null)
            {
                return new ValidationResult { IsValid = false, ErrorMessage = "فاکتور قبلاً برای این ویزیت ایجاد شده است." };
            }

            return new ValidationResult { IsValid = true };
        }

        /// <summary>
        /// Gets available workflow actions for an appointment
        /// </summary>
        /// <param name="appointmentId">The appointment ID</param>
        /// <returns>Available workflow actions</returns>
        public async Task<AppointmentWorkflowActions> GetAppointmentWorkflowActions(long appointmentId)
        {
            var appointment = await _context.Appointments
                .Include(a => a.AppointmentStatus)
                .Include(a => a.Visit).ThenInclude(v => v!.Bills)
                .Include(v => v.Bills)
                .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId);

            if (appointment == null)
            {
                return new AppointmentWorkflowActions { AppointmentId = appointmentId };
            }

            // The bill can come from the appointment or from its visit.
            var bill = appointment.Bills.Concat(appointment.Visit?.Bills ?? Enumerable.Empty<Bill>()).MaxBy(b => b.Id);
            var actions = new AppointmentWorkflowActions
            {
                AppointmentId = appointmentId,
                Status = appointment.AppointmentStatus.AppointmentStatusTitle_En,
                CanCreateVisit = appointment.AppointmentStatusId == Controllers.AppointmentStatus.Completed_2 && appointment.Visit == null,
                // With a visit, the bill belongs to the visit, which knows every service.
                CanGenerateBill = appointment.AppointmentStatusId == Controllers.AppointmentStatus.Completed_2 && appointment.Visit == null && bill == null,
                HasVisit = appointment.Visit != null,
                VisitId = appointment.Visit?.VisitId ?? 0,
                HasBill = bill != null,
                BillId = bill?.Id ?? 0
            };

            return actions;
        }

        /// <summary>
        /// Gets available workflow actions for a visit
        /// </summary>
        /// <param name="visitId">The visit ID</param>
        /// <returns>Available workflow actions</returns>
        public async Task<VisitWorkflowActions> GetVisitWorkflowActions(long visitId)
        {
            var visit = await _context.Visits
                .Include(v => v.PatientVisitServices)
                .Include(v => v.Bills)
                .FirstOrDefaultAsync(v => v.VisitId == visitId);

            if (visit == null)
            {
                return new VisitWorkflowActions { VisitId = visitId };
            }

            var bill = visit.Bills?.Any() ?? false 
                ?  visit.Bills.LastOrDefault()
                : null;

            var actions = new VisitWorkflowActions
            {
                VisitId = visitId,
                HasServices = visit.PatientVisitServices.Any(),
                CanGenerateBill = visit.VisitStatus == VisitService.Completed && visit.PatientVisitServices.Any() && bill == null,
                HasBill = bill != null,
                BillId = bill?.Id,
                BillNumber = bill?.BillNumber
            };

            return actions;
        }

        /// <summary>
        /// Gets the complete workflow status for an appointment
        /// </summary>
        /// <param name="appointmentId">The appointment ID</param>
        /// <returns>Complete workflow status</returns>
        public async Task<AppointmentWorkflowStatus> GetAppointmentWorkflowStatus(long appointmentId)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Employee)
                .Include(a => a.Service)
                .Include(a => a.Visit)
                    .ThenInclude(v => v.PatientVisitServices)
                    .ThenInclude(pvs => pvs.Service)
                .Include(v => v.Bills)
                .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId);

            if (appointment == null)
            {
                return new AppointmentWorkflowStatus { AppointmentId = appointmentId };
            }

            var bill = appointment.Bills?.Any() ?? false 
                ?  appointment.Bills.LastOrDefault()
                : null;

            var status = new AppointmentWorkflowStatus
            {
                AppointmentId = appointmentId,
                AppointmentDateTime = appointment.StartTime,
                Status = appointment.AppointmentStatus.AppointmentStatusTitle_En,
                PatientName = $"{appointment.Patient.FirstName} {appointment.Patient.LastName}",
                DoctorName = $"{appointment.Employee.FirstName} {appointment.Employee.LastName}",
                ServiceName = appointment.Service?.Name,
                HasVisit = appointment.Visit != null,
                VisitId = appointment.Visit?.VisitId,
                VisitDateTime = appointment.StartTime,
                VisitServicesCount = appointment.Visit?.PatientVisitServices.Count ?? 0,
                HasBill = appointment.Bills?.Any() ?? false,
                BillId = bill?.Id,
                BillNumber = bill?.BillNumber,
                BillStatus = bill?.BillStatus.StatusName,
                TotalCost = appointment.Visit == null ? 0 : (await _prices.Load(appointment.PatientId)).Total(appointment.Visit)
            };

            return status;
        }
    }

    // Result classes
    public class WorkflowResult<T>
    {
        public bool IsSuccess { get; set; }
        public string Message { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public T? Data { get; set; }
    }

    public class ValidationResult
    {
        public bool IsValid { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
    }

    public class VisitResult
    {
        public long VisitId { get; set; }
        public long AppointmentId { get; set; }
        public long PatientId { get; set; }
    }

    public class BillResult
    {
        public long BillId { get; set; }
        public string BillNumber { get; set; } = string.Empty;
        public long? AppointmentId { get; set; }
        public long? VisitId { get; set; }
        public decimal TotalCost { get; set; }
    }

    // Workflow Actions classes
    public class AppointmentWorkflowActions
    {
        public long AppointmentId { get; set; }
        public string Status { get; set; } = string.Empty;
        public bool CanCreateVisit { get; set; }
        public bool CanGenerateBill { get; set; }
        
        public bool HasVisit { get; set; }
        public long VisitId { get; set; }

        public bool HasBill { get; set; }
        public long BillId { get; set; }
    }

    public class VisitWorkflowActions
    {
        public long VisitId { get; set; }
        public bool HasServices { get; set; }
        public bool CanGenerateBill { get; set; }
        public bool HasBill { get; set; }
        public long? BillId { get; set; }
        public string? BillNumber { get; set; }
    }

    public class AppointmentWorkflowStatus
    {
        public long AppointmentId { get; set; }
        public DateTime AppointmentDateTime { get; set; }
        public string Status { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty;
        public string DoctorName { get; set; } = string.Empty;
        public string? ServiceName { get; set; }
        public bool HasVisit { get; set; }
        public long? VisitId { get; set; }
        public DateTime? VisitDateTime { get; set; }
        public int VisitServicesCount { get; set; }
        public bool HasBill { get; set; }
        public long? BillId { get; set; }
        public string? BillNumber { get; set; }
        public string? BillStatus { get; set; }
        public decimal TotalCost { get; set; }
    }
}