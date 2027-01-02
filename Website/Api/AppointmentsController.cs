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
    public class AppointmentsController : ControllerBase
    {
        private readonly ClinicDataContext _context;
        private readonly AppointmentService _appointmentService;
        private readonly ILogger<AppointmentsController> _logger;

        private readonly MoneyService _money;
        private readonly PriceService _prices;

        public AppointmentsController(ClinicDataContext context, AppointmentService appointmentService, ILogger<AppointmentsController> logger, MoneyService money, PriceService prices)
        {
            _prices = prices;
            _money = money;
            _context = context;
            _appointmentService = appointmentService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetAppointments([FromQuery] DateTime? date = null, [FromQuery] string? status = null)
        {
            try
            {
                var query = _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Service)
                .Include(a => a.Employee)
                .Include(a => a.AppointmentStatus)
                .Include(a => a.Room)
                .AsQueryable();

            if (date.HasValue)
                query = query.Where(a => a.StartTime.Date == date.Value.Date);
            if (!string.IsNullOrEmpty(status))
                query = query.Where(a => a.AppointmentStatus.AppointmentStatusTitle == status || a.AppointmentStatus.AppointmentStatusTitle_En == status);

            var appointments = await query.Select(a => new AppointmentDto
            {
                AppointmentId = a.AppointmentId,
                PatientId = a.PatientId,
                PatientName = $"{a.Patient.FirstName} {a.Patient.LastName}",
                ServiceId = a.ServiceId,
                ServiceName = a.Service.Name,
                ServicePrice = a.Service.Price,
                ClinicBranchId = a.ClinicBranchId,
                ServiceDurationMinutes = a.Service.Duration,
                EmployeeId = a.EmployeeId,
                EmployeeName = a.Employee != null ? $"{a.Employee.FirstName} {a.Employee.LastName}" : null,
                RoomId = a.RoomId,
                RoomName = a.Room != null ? a.Room.RoomTitle : null,
                StartTime = a.StartTime,
                EndTime = a.EndTime,
                StatusName = a.AppointmentStatus.AppointmentStatusTitle,
                PatientNotes = a.PatientNotes,
                ClinicalNotes = a.ClinicalNotes,
                TreatmentNotes = a.TreatmentNotes,
                CreatedAt = a.CreatedAt
            }).ToListAsync();
                var prices = await _prices.Load(appointments.Select(a => a.PatientId).ToArray());
                appointments.ForEach(a => a.ServicePrice = _money.FromStored(
                    prices.Get(a.ServiceId, a.ServicePrice, a.PatientId, a.ClinicBranchId)));

                return Ok(new ApiResponse<IEnumerable<AppointmentDto>>
                {
                    Success = true,
                    Data = appointments
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving appointments. Date: {Date}, Status: {Status}", date, status);
                
                var isDevelopment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
                return StatusCode(500, new ApiResponse<IEnumerable<AppointmentDto>>
                {
                    Success = false,
                    Message = $"Error retrieving appointments: {ex.Message}",
                    Errors = new List<string> 
                    { 
                        ex.Message,
                        isDevelopment ? ex.StackTrace : null
                    }.Where(e => !string.IsNullOrEmpty(e)).ToList()
                });
            }
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetAppointment(long id)
        {
            try
            {
                var appointment = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Service)
                .Include(a => a.Employee)
                .Include(a => a.AppointmentStatus)
                .Include(a => a.Room)
                .FirstOrDefaultAsync(a => a.AppointmentId == id);

            if (appointment == null)
                return NotFound(new ApiResponse<AppointmentDto> { Success = false, Message = "Appointment not found" });

            var dto = new AppointmentDto
            {
                AppointmentId = appointment.AppointmentId,
                PatientId = appointment.PatientId,
                PatientName = $"{appointment.Patient.FirstName} {appointment.Patient.LastName}",
                ServiceId = appointment.ServiceId,
                ServiceName = appointment.Service.Name,
                ServicePrice = _money.FromStored((await _prices.Load(appointment.PatientId))
                    .Get(appointment.Service, appointment.PatientId, appointment.ClinicBranchId)),
                ClinicBranchId = appointment.ClinicBranchId,
                ServiceDurationMinutes = appointment.Service.Duration,
                EmployeeId = appointment.EmployeeId,
                EmployeeName = appointment.Employee != null ? $"{appointment.Employee.FirstName} {appointment.Employee.LastName}" : null,
                RoomId = appointment.RoomId,
                RoomName = appointment.Room != null ? appointment.Room.RoomTitle : null,
                StartTime = appointment.StartTime,
                EndTime = appointment.EndTime,
                StatusName = appointment.AppointmentStatus.AppointmentStatusTitle,
                PatientNotes = appointment.PatientNotes,
                ClinicalNotes = appointment.ClinicalNotes,
                TreatmentNotes = appointment.TreatmentNotes,
                CreatedAt = appointment.CreatedAt
            };

                return Ok(new ApiResponse<AppointmentDto> { Success = true, Data = dto });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving appointment with ID: {AppointmentId}", id);
                
                var isDevelopment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
                return StatusCode(500, new ApiResponse<AppointmentDto>
                {
                    Success = false,
                    Message = $"Error retrieving appointment: {ex.Message}",
                    Errors = new List<string> 
                    { 
                        ex.Message,
                        isDevelopment ? ex.StackTrace : null
                    }.Where(e => !string.IsNullOrEmpty(e)).ToList()
                });
            }
        }

        [HttpPost]
        public async Task<IActionResult> CreateAppointment([FromBody] CreateAppointmentDto dto) {
            if (!ModelState.IsValid) {
                return BadRequest(new ApiResponse<AppointmentDto> { Success = false, Message = "Invalid data" });
            }

            try
            {
                var appointment = new Appointment
                {
                    PatientId = dto.PatientId,
                    ServiceId = dto.ServiceId,
                    StartTime = dto.StartTime,
                    EmployeeId = dto.EmployeeId,
                    RoomId = dto.RoomId,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = GetCurrentUserId(),
                    AppointmentStatusId = Controllers.AppointmentStatus.Scheduled_3,
                    PatientNotes = dto.Notes,
                    ClinicalNotes = dto.Notes,
                    TreatmentNotes = dto.Notes
                };

                await _appointmentService.ApplyBookingDetails(appointment);
                var conflicts = await _appointmentService.DetectConflicts(appointment);
                if (conflicts.Any())
                    return Conflict(new ApiResponse<AppointmentDto> { Success = false, Message = "The time slot is not available", Errors = conflicts });

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(GetAppointment), new { id = appointment.AppointmentId },
                    new ApiResponse<AppointmentDto> { Success = true, Message = "Appointment created" });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new ApiResponse<AppointmentDto> { Success = false, Message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Error creating appointment. PatientId: {PatientId}, ServiceId: {ServiceId}, StartTime: {StartTime}",
                    dto.PatientId, dto.ServiceId, dto.StartTime);
                
                var isDevelopment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
                return StatusCode(500, new ApiResponse<AppointmentDto>
                {
                    Success = false,
                    Message = $"Error creating appointment: {ex.Message}",
                    Errors = new List<string> 
                    { 
                        ex.Message,
                        isDevelopment ? ex.StackTrace : null
                    }.Where(e => !string.IsNullOrEmpty(e)).ToList()
                });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateAppointment(long id, [FromBody] UpdateAppointmentDto dto)
        {
            try
            {
                var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null)
                return NotFound(new ApiResponse<AppointmentDto> { Success = false, Message = "Appointment not found" });

                if (dto.StartTime != default)
                    appointment.StartTime = dto.StartTime;
                appointment.EmployeeId = dto.EmployeeId ?? appointment.EmployeeId;
                appointment.RoomId = dto.RoomId ?? appointment.RoomId;
                appointment.UpdatedAt = DateTime.UtcNow;
                appointment.UpdatedBy = GetCurrentUserId();

                await _appointmentService.ApplyBookingDetails(appointment);
                var conflicts = await _appointmentService.DetectConflicts(appointment);
                if (conflicts.Any())
                    return Conflict(new ApiResponse<AppointmentDto> { Success = false, Message = "The time slot is not available", Errors = conflicts });

            appointment.PatientNotes = dto.Notes ?? appointment.PatientNotes;
            appointment.ClinicalNotes = dto.Notes ?? appointment.ClinicalNotes;

            await _context.SaveChangesAsync();

                return Ok(new ApiResponse<bool> { Success = true, Message = "Appointment updated" });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new ApiResponse<bool> { Success = false, Message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating appointment with ID: {AppointmentId}", id);
                
                var isDevelopment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
                return StatusCode(500, new ApiResponse<bool>
                {
                    Success = false,
                    Message = $"Error updating appointment: {ex.Message}",
                    Errors = new List<string> 
                    { 
                        ex.Message,
                        isDevelopment ? ex.StackTrace : null
                    }.Where(e => !string.IsNullOrEmpty(e)).ToList()
                });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> CancelAppointment(long id)
        {
            try
            {
                var appointment = await _context.Appointments.FindAsync(id);
            if (appointment == null)
                return NotFound(new ApiResponse<bool> { Success = false, Message = "Appointment not found" });

            appointment.AppointmentStatusId = 4; // Cancelled status
            await _context.SaveChangesAsync();

                return Ok(new ApiResponse<bool> { Success = true, Message = "Appointment cancelled" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error cancelling appointment with ID: {AppointmentId}", id);
                
                var isDevelopment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
                return StatusCode(500, new ApiResponse<bool>
                {
                    Success = false,
                    Message = $"Error cancelling appointment: {ex.Message}",
                    Errors = new List<string> 
                    { 
                        ex.Message,
                        isDevelopment ? ex.StackTrace : null
                    }.Where(e => !string.IsNullOrEmpty(e)).ToList()
                });
            }
        }

        private long GetCurrentUserId() =>
            long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new InvalidOperationException("The token has no user ID."));
    }
}
