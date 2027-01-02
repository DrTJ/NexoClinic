using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using RoyaClinic.Website.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Models.Api;
using RoyaClinic.Website.Services;

namespace RoyaClinic.Website.Api
{
    [Route("api/v{version:apiVersion}/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Policy = AuthorizationConstants.ClinicStaffPolicy)]
    [ApiVersion("1.0")]
    public class BillsController : ControllerBase
    {
        private readonly ClinicDataContext _context;
        private readonly BillingService _billingService;
        private readonly ILogger<BillsController> _logger;

        private readonly MoneyService _money;

        public BillsController(ClinicDataContext context, BillingService billingService, ILogger<BillsController> logger, MoneyService money)
        {
            _money = money;
            _context = context;
            _billingService = billingService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetBills([FromQuery] long? patientId = null, [FromQuery] int? statusId = null)
        {
            try
            {
                var query = _context.Bills
                .Include(b => b.Patient)
                .Include(b => b.Visit)
                    .ThenInclude(v => v.Appointment)
                        .ThenInclude(a => a.Patient)
                .Include(b => b.BillStatus)
                .Include(b => b.PaymentMethod)
                .Include(b => b.BillPayments)
                .AsQueryable();

            if (patientId.HasValue)
                query = query.Where(b => b.PatientId == patientId.Value || b.Visit.Appointment.PatientId == patientId.Value);
            if (statusId.HasValue)
                query = query.Where(b => b.BillStatusId == statusId.Value);

            var bills = await query.Select(b => new BillDto
            {
                BillId = b.Id,
                BillNumber = b.BillNumber,
                PatientId = b.PatientId,
                PatientName = $"{b.Patient.FirstName} {b.Patient.LastName}",
                // PatientName = b.Patient != null 
                //     ? $"{b.Patient.FirstName} {b.Patient.LastName}" 
                //     : b.Visit?.Appointment?.Patient != null 
                //         ? $"{b.Visit.Appointment.Patient.FirstName} {b.Visit.Appointment.Patient.LastName}"
                //         : null,
                VisitId = b.VisitId,
                AppointmentId = b.AppointmentId,
                ServiceId = b.ServiceId ?? -1,
                ServiceName = b.Service.Name,
                TotalCost = b.TotalCost,
                InsuranceCoverageAmount = b.InsuranceCoverageAmount,
                PatientPayAmount = b.PatientPayAmount,
                StatusName = b.BillStatus.StatusName,
                DueDate = b.DueDate,
                CreatedAt = b.CreatedAt,
                PaymentMethodId = b.PaymentMethodId,
                PaymentMethodName = b.PaymentMethod.MethodName,
                Payments = b.BillPayments.Select(bp => new BillPaymentDto
                {
                    BillId = bp.BillId,
                    PaymentId = bp.PaymentId,
                    TotalPaid = bp.TotalPaid,
                    PaymentDate = bp.PaidAt,
                    PaymentMethodName = bp.PaymentMethod.MethodName,
                    ReferenceNumber = bp.ReferenceNumber,
                    Notes = "" // bp.Notes
                }).ToList()
            }).ToListAsync();
                bills.ForEach(ConvertToCurrentCurrency);

                return Ok(new ApiResponse<IEnumerable<BillDto>> { Success = true, Data = bills });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving bills. PatientId: {PatientId}, StatusId: {StatusId}", patientId, statusId);
                
                var isDevelopment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
                return StatusCode(500, new ApiResponse<IEnumerable<BillDto>>
                {
                    Success = false,
                    Message = $"Error retrieving bills: {ex.Message}",
                    Errors = new List<string> 
                    { 
                        ex.Message,
                        isDevelopment ? ex.StackTrace : null
                    }.Where(e => !string.IsNullOrEmpty(e)).ToList()
                });
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetBill(long id)
        {
            try
            {
                var bill = await _context.Bills
                .Include(b => b.Patient)
                .Include(b => b.Visit)
                    .ThenInclude(v => v.Appointment)
                        .ThenInclude(a => a.Patient)
                .Include(b => b.BillStatus)
                .Include(b => b.PaymentMethod)
                .Include(b => b.BillPayments)
                    .ThenInclude(bp => bp.PaymentMethod)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (bill == null)
                return NotFound(new ApiResponse<BillDto> { Success = false, Message = "Bill not found" });

            var dto = new BillDto
            {
                BillId = bill.Id,
                BillNumber = bill.BillNumber,
                PatientId = bill.PatientId,
                PatientName = bill.Patient != null ? $"{bill.Patient.FirstName} {bill.Patient.LastName}" :
                    bill.Visit?.Appointment?.Patient != null ? $"{bill.Visit.Appointment.Patient.FirstName} {bill.Visit.Appointment.Patient.LastName}" : null,
                VisitId = bill.VisitId,
                AppointmentId = bill.AppointmentId,
                ServiceId = bill.ServiceId ?? -1,
                ServiceName = bill.Service.Name,
                TotalCost = bill.TotalCost,
                InsuranceCoverageAmount = bill.InsuranceCoverageAmount,
                PatientPayAmount = bill.PatientPayAmount,
                StatusName = bill.BillStatus.StatusName,
                DueDate = bill.DueDate,
                CreatedAt = bill.CreatedAt,
                PaymentMethodId = bill.PaymentMethodId,
                PaymentMethodName = bill.PaymentMethod?.MethodName,
                Payments = bill.BillPayments.Select(bp => new BillPaymentDto
                {
                    BillId = bp.BillId,
                    PaymentId = bp.PaymentId,
                    TotalPaid = bp.TotalPaid,
                    PaymentDate = bp.PaidAt,
                    PaymentMethodName = bp.PaymentMethod.MethodName,
                    ReferenceNumber = bp.ReferenceNumber,
                    // Notes = bp.Notes
                }).ToList()
            };

                ConvertToCurrentCurrency(dto);
                return Ok(new ApiResponse<BillDto> { Success = true, Data = dto });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving bill with ID: {BillId}", id);
                
                var isDevelopment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
                return StatusCode(500, new ApiResponse<BillDto>
                {
                    Success = false,
                    Message = $"Error retrieving bill: {ex.Message}",
                    Errors = new List<string> 
                    { 
                        ex.Message,
                        isDevelopment ? ex.StackTrace : null
                    }.Where(e => !string.IsNullOrEmpty(e)).ToList()
                });
            }
        }

        [HttpPost]
        public async Task<IActionResult> CreateBill([FromBody] CreateBillDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(new ApiResponse<BillDto> { Success = false, Message = "Invalid data" });

            try
            {
                dto.TotalCost = _money.ToStored(dto.TotalCost, currencyId: dto.CurrencyId);
                dto.PatientPayAmount = _money.ToStored(dto.PatientPayAmount, currencyId: dto.CurrencyId);
                if (dto.InsuranceCoverageAmount.HasValue)
                    dto.InsuranceCoverageAmount = _money.ToStored(dto.InsuranceCoverageAmount.Value, currencyId: dto.CurrencyId);

                // Without an amount from the caller, the percentages of the clinic decide.
                if (dto.InsuranceCoverageAmount == null && dto.PatientPayAmount <= 0)
                    dto.InsuranceCoverageAmount = (await _billingService.CalculateInsuranceCoverage(dto.PatientId, dto.ServiceId, dto.TotalCost)).Amount;

                var bill = new Bill
            {
                PatientId = dto.PatientId,
                VisitId = dto.VisitId,
                AppointmentId = dto.AppointmentId,
                ServiceId = dto.ServiceId,
                TotalCost = dto.TotalCost,
                InsuranceCoverageAmount = dto.InsuranceCoverageAmount ?? 0,
                PatientPayAmount = dto.PatientPayAmount > 0 ? dto.PatientPayAmount : dto.TotalCost - (dto.InsuranceCoverageAmount ?? 0),
                BillStatusId = 1, // Pending
                DueDate = dto.DueDate,
                Notes = "",
                CreatedAt = DateTime.UtcNow,
                CreatedBy = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
                BillNumber = await _billingService.GenerateBillNumber()
            };

            _context.Bills.Add(bill);
            await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(GetBill), new { id = bill.Id },
                    new ApiResponse<BillDto> { Success = true, Message = "Bill created" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Error creating bill. PatientId: {PatientId}, VisitId: {VisitId}, TotalCost: {TotalCost}",
                    dto.PatientId, dto.VisitId, dto.TotalCost);
                
                var isDevelopment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
                return StatusCode(500, new ApiResponse<BillDto>
                {
                    Success = false,
                    Message = $"Error creating bill: {ex.Message}",
                    Errors = new List<string> 
                    { 
                        ex.Message,
                        isDevelopment ? ex.StackTrace : null
                    }.Where(e => !string.IsNullOrEmpty(e)).ToList()
                });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateBill(long id, [FromBody] UpdateBillDto dto)
        {
            try
            {
                var bill = await _context.Bills.FindAsync(id);
            if (bill == null) {
                return NotFound(new ApiResponse<BillDto> { Success = false, Message = "Bill not found" });
            }

            if (dto.TotalCost.HasValue) {
                bill.TotalCost = _money.ToStored(dto.TotalCost.Value, bill.TotalCost, dto.CurrencyId);
            }

            if (dto.InsuranceCoverageAmount.HasValue) {
                bill.InsuranceCoverageAmount = _money.ToStored(dto.InsuranceCoverageAmount.Value, bill.InsuranceCoverageAmount, dto.CurrencyId);
            }

            if (dto.PatientPayAmount.HasValue) {
                bill.PatientPayAmount = _money.ToStored(dto.PatientPayAmount.Value, bill.PatientPayAmount, dto.CurrencyId);
            }

            if (dto.DueDate.HasValue) {
                bill.DueDate = dto.DueDate;
            }

            if (dto.PaymentMethodId.HasValue) {
                bill.PaymentMethodId = dto.PaymentMethodId;
            }

            await _context.SaveChangesAsync();

                return Ok(new ApiResponse<bool> { Success = true, Message = "Bill updated" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating bill with ID: {BillId}", id);
                
                var isDevelopment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
                return StatusCode(500, new ApiResponse<bool>
                {
                    Success = false,
                    Message = $"Error updating bill: {ex.Message}",
                    Errors = new List<string> 
                    { 
                        ex.Message,
                        isDevelopment ? ex.StackTrace : null
                    }.Where(e => !string.IsNullOrEmpty(e)).ToList()
                });
            }
        }

        [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Policy = AuthorizationConstants.ReceptionistOrAdminPolicy)]
        [HttpPost("{id}/payments")]
        public async Task<IActionResult> RecordPayment(long id, [FromBody] RecordPaymentDto dto)
        {
            try
            {
                if (!await _context.Bills.AnyAsync(b => b.Id == id))
                    return NotFound(new ApiResponse<bool> { Success = false, Message = "Bill not found" });

                var userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var amount = _money.ToStored(
                    dto.Amount, await _billingService.CalculateOutstandingBalance(id), dto.CurrencyId);
                await _billingService.RecordPayment(id, amount, dto.PaymentMethodId, null, userId, dto.ReferenceNumber);

                return Ok(new ApiResponse<bool> { Success = true, Message = "Payment recorded" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error recording payment for bill ID: {BillId}, Amount: {Amount}", id, dto.Amount);
                
                var isDevelopment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
                return StatusCode(500, new ApiResponse<bool>
                {
                    Success = false,
                    Message = $"Error recording payment: {ex.Message}",
                    Errors = new List<string> 
                    { 
                        ex.Message,
                        isDevelopment ? ex.StackTrace : null
                    }.Where(e => !string.IsNullOrEmpty(e)).ToList()
                });
            }
        }

        private void ConvertToCurrentCurrency(BillDto bill)
        {
            bill.TotalCost = _money.FromStored(bill.TotalCost);
            bill.InsuranceCoverageAmount = bill.InsuranceCoverageAmount.HasValue ? _money.FromStored(bill.InsuranceCoverageAmount.Value) : null;
            bill.PatientPayAmount = bill.PatientPayAmount.HasValue ? _money.FromStored(bill.PatientPayAmount.Value) : null;
            bill.Payments?.ForEach(p => p.TotalPaid = _money.FromStored(p.TotalPaid));
            bill.Currency = _money.Current.Title;
        }
    }
}
