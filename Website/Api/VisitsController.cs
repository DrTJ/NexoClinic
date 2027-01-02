using Microsoft.AspNetCore.Authentication.JwtBearer;
using RoyaClinic.Website.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Models.Api;

namespace RoyaClinic.Website.Api
{
    [Route("api/v{version:apiVersion}/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Policy = AuthorizationConstants.ClinicStaffPolicy)]
    [ApiVersion("1.0")]
    public class VisitsController : ControllerBase
    {
        private readonly ClinicDataContext _context;
        private readonly ILogger<VisitsController> _logger;

        private readonly MoneyService _money;
        private readonly PriceService _prices;

        public VisitsController(ClinicDataContext context, ILogger<VisitsController> logger, MoneyService money, PriceService prices)
        {
            _prices = prices;
            _money = money;
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetVisits([FromQuery] long? patientId = null)
        {
            try
            {
                var query = _context.Visits
                .Include(v => v.Patient)
                .Include(v => v.MainPractitioner)
                .Include(v => v.VisitType)
                .Include(v => v.PatientVisitServices)
                    .ThenInclude(pvs => pvs.Service)
                .AsQueryable();

            if (patientId.HasValue)
                query = query.Where(v => v.PatientId == patientId.Value);

            var visits = await query.Select(v => new VisitDto
            {
                ClinicBranchId = v.ClinicBranchId,
                VisitId = v.VisitId,
                AppointmentId = v.AppointmentId,
                PatientId = v.PatientId,
                PatientName = $"{v.Patient.FirstName} {v.Patient.LastName}",
                EmployeeId = v.MainPractitionerId,
                EmployeeName = v.MainPractitioner != null ? $"{v.MainPractitioner.FirstName} {v.MainPractitioner.LastName}" : null,
                VisitTypeId = v.VisitTypeId,
                VisitTypeName = v.VisitType.TypeName,
                VisitDate = v.VisitDateTime,
                Diagnosis = v.Diagnosis,
                Treatment = v.Treatment,
                Notes = v.AdditionalNotes,
                DurationMinutes = v.VisitDuration,
                CreatedAt = v.CreatedAt,
                Services = v.PatientVisitServices.Select(pvs => new VisitServiceDto
                {
                    VisitId = pvs.VisitId,
                    EmployeeId = pvs.EmployeeId,
                    ServiceId = pvs.ServiceId,
                    ServiceName = pvs.Service.Name,
                    ServicePrice = pvs.Service.Price,
                    Notes = pvs.Description
                }).ToList()
            }).ToListAsync();
                var prices = await _prices.Load(visits.Select(v => v.PatientId).ToArray());
                foreach (var visit in visits)
                    foreach (var service in visit.Services)
                        service.ServicePrice = _money.FromStored(
                            prices.Get(service.ServiceId, service.ServicePrice, visit.PatientId, visit.ClinicBranchId));

                return Ok(new ApiResponse<IEnumerable<VisitDto>> { Success = true, Data = visits });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving visits. PatientId: {PatientId}", patientId);
                
                var isDevelopment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
                return StatusCode(500, new ApiResponse<IEnumerable<VisitDto>>
                {
                    Success = false,
                    Message = $"Error retrieving visits: {ex.Message}",
                    Errors = new List<string> 
                    { 
                        ex.Message,
                        isDevelopment ? ex.StackTrace : null
                    }.Where(e => !string.IsNullOrEmpty(e)).ToList()
                });
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetVisit(long id)
        {
            try
            {
                var visit = await _context.Visits
                .Include(v => v.Patient)
                .Include(v => v.MainPractitioner)
                .Include(v => v.VisitType)
                .Include(v => v.PatientVisitServices)
                    .ThenInclude(pvs => pvs.Service)
                .FirstOrDefaultAsync(v => v.VisitId == id);

            if (visit == null)
                return NotFound(new ApiResponse<VisitDto> { Success = false, Message = "Visit not found" });

            var prices = await _prices.Load(visit.PatientId);
            var dto = new VisitDto
            {
                ClinicBranchId = visit.ClinicBranchId,
                VisitId = visit.VisitId,
                AppointmentId = visit.AppointmentId,
                PatientId = visit.PatientId,
                PatientName = $"{visit.Patient.FirstName} {visit.Patient.LastName}",
                EmployeeId = visit.MainPractitionerId,
                EmployeeName = visit.MainPractitioner != null ? $"{visit.MainPractitioner.FirstName} {visit.MainPractitioner.LastName}" : null,
                VisitTypeId = visit.VisitTypeId,
                VisitTypeName = visit.VisitType?.TypeName,
                VisitDate = visit.VisitDateTime,
                Diagnosis = visit.Diagnosis,
                Treatment = visit.Treatment,
                Notes = visit.AdditionalNotes,
                DurationMinutes = visit.VisitDuration,
                CreatedAt = visit.CreatedAt,
                Services = visit.PatientVisitServices.Select(pvs => new VisitServiceDto
                {
                    VisitId = pvs.VisitId,
                    EmployeeId = pvs.EmployeeId,
                    ServiceId = pvs.ServiceId,
                    ServiceName = pvs.Service.Name,
                    ServicePrice = _money.FromStored(prices.Get(pvs.Service, visit.PatientId, visit.ClinicBranchId)),
                    Notes = pvs.Description
                }).ToList()
            };

                return Ok(new ApiResponse<VisitDto> { Success = true, Data = dto });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving visit with ID: {VisitId}", id);
                
                var isDevelopment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
                return StatusCode(500, new ApiResponse<VisitDto>
                {
                    Success = false,
                    Message = $"Error retrieving visit: {ex.Message}",
                    Errors = new List<string> 
                    { 
                        ex.Message,
                        isDevelopment ? ex.StackTrace : null
                    }.Where(e => !string.IsNullOrEmpty(e)).ToList()
                });
            }
        }

        [HttpPost]
        public async Task<IActionResult> CreateVisit([FromBody] CreateVisitDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(new ApiResponse<VisitDto> { Success = false, Message = "Invalid data" });

            try
            {
                var visit = new Visit
            {
                AppointmentId = dto.AppointmentId,
                PatientId = dto.PatientId,
                MainPractitionerId = dto.EmployeeId,
                VisitTypeId = dto.VisitTypeId,
                VisitDateTime = dto.VisitDate,
                Diagnosis = dto.Diagnosis ?? "",
                Treatment = dto.Treatment ?? "",
                AdditionalNotes = dto.Notes ?? "",
                Description = "",
                PrescriptionDetails = "",
                ServicesReceivedSummary = "",
                VisitStatus = dto.VisitDate <= DateTime.Now ? "Completed" : "Scheduled",
                ClinicBranchId = await _context.Employees
                    .Where(e => e.EmployeeId == dto.EmployeeId)
                    .Select(e => e.ClinicBranchId)
                    .FirstOrDefaultAsync(),
                VisitDuration = dto.DurationMinutes,
                CreatedAt = DateTime.UtcNow
            };

            _context.Visits.Add(visit);
            await _context.SaveChangesAsync();

            // Add services
            if (dto.Services.Any())
            {
                foreach (var serviceDto in dto.Services)
                {
                    var visitService = new PatientVisitService
                    {
                        VisitId = visit.VisitId,
                        ServiceId = serviceDto.ServiceId,
                        EmployeeId = visit.MainPractitionerId,
                        Description = serviceDto.Notes ?? "",
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.PatientVisitServices.Add(visitService);
                }
                await _context.SaveChangesAsync();
            }

                return CreatedAtAction(nameof(GetVisit), new { id = visit.VisitId },
                    new ApiResponse<VisitDto> { Success = true, Message = "Visit created" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Error creating visit. PatientId: {PatientId}, AppointmentId: {AppointmentId}, VisitDate: {VisitDate}",
                    dto.PatientId, dto.AppointmentId, dto.VisitDate);
                
                var isDevelopment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
                return StatusCode(500, new ApiResponse<VisitDto>
                {
                    Success = false,
                    Message = $"Error creating visit: {ex.Message}",
                    Errors = new List<string> 
                    { 
                        ex.Message,
                        isDevelopment ? ex.StackTrace : null
                    }.Where(e => !string.IsNullOrEmpty(e)).ToList()
                });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateVisit(long id, [FromBody] UpdateVisitDto dto)
        {
            try
            {
                var visit = await _context.Visits.FindAsync(id);
            if (visit == null)
                return NotFound(new ApiResponse<VisitDto> { Success = false, Message = "Visit not found" });

            if (dto.EmployeeId.HasValue) visit.MainPractitionerId = dto.EmployeeId.Value;
            if (dto.VisitTypeId.HasValue) visit.VisitTypeId = dto.VisitTypeId.Value;
            if (dto.VisitDate.HasValue) visit.VisitDateTime = dto.VisitDate.Value;
            if (!string.IsNullOrEmpty(dto.Diagnosis)) visit.Diagnosis = dto.Diagnosis;
            if (!string.IsNullOrEmpty(dto.Treatment)) visit.Treatment = dto.Treatment;
            if (!string.IsNullOrEmpty(dto.Notes)) visit.AdditionalNotes = dto.Notes;
            if (dto.DurationMinutes.HasValue) visit.VisitDuration = dto.DurationMinutes;

            await _context.SaveChangesAsync();

                return Ok(new ApiResponse<bool> { Success = true, Message = "Visit updated" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating visit with ID: {VisitId}", id);
                
                var isDevelopment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
                return StatusCode(500, new ApiResponse<bool>
                {
                    Success = false,
                    Message = $"Error updating visit: {ex.Message}",
                    Errors = new List<string> 
                    { 
                        ex.Message,
                        isDevelopment ? ex.StackTrace : null
                    }.Where(e => !string.IsNullOrEmpty(e)).ToList()
                });
            }
        }
    }
}
