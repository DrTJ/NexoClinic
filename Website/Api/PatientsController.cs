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
    public class PatientsController : ControllerBase
    {
        private readonly ClinicDataContext _context;
        private readonly ILogger<PatientsController> _logger;

        private readonly PatientRegistry _registry;

        public PatientsController(ClinicDataContext context, ILogger<PatientsController> logger, PatientRegistry registry)
        {
            _registry = registry;
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// Get all patients
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(ApiResponse<IEnumerable<PatientDto>>), 200)]
        public async Task<IActionResult> GetPatients(
            [FromQuery] string? search = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            try
            {
                var query = _context.Patients
                    .Include(p => p.Gender)
                    .Include(p => p.City).ThenInclude(c => c.State)
                    .Include(p => p.Insurance).ThenInclude(i => i.InsuranceType)
                    .Include(p => p.ComplementaryInsurance) // .ThenInclude(i => i.InsuranceType)
                    .Where(p => !p.IsDeleted);

                // Apply search filter
                if (!string.IsNullOrEmpty(search))
                {
                    query = query.Where(p =>
                        p.FirstName.Contains(search) ||
                        p.LastName.Contains(search) ||
                        p.Phone.Contains(search) ||
                        (p.Email != null && p.Email.Contains(search)));
                }

                // Apply pagination
                var totalCount = await query.CountAsync();
                var patients = await query
                    .OrderBy(p => p.LastName)
                    .ThenBy(p => p.FirstName)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(p => new PatientDto
                    {
                        PatientId = p.PatientId,
                        PatientCode = p.PatientCode,
                        FirstName = p.FirstName,
                        LastName = p.LastName,
                        PhoneNumber = p.Phone,
                        Email = p.Email,
                        DateOfBirth = p.DateOfBirth.ToDateTime(new TimeOnly(0, 0)),
                        GenderName = p.Gender.GenderName,
                        Address = p.Address,
                        CityName = p.City.CityName,
                        StateName = p.City.State.StateName,
                        InsuranceTypeName = p.Insurance.InsuranceType.InsuranceTypeTitle,
                        ComplementaryInsuranceName = p.ComplementaryInsurance != null ?
                            p.ComplementaryInsurance.InsuranceName : null,
                        RegistrationDate = p.CreatedAt,
                        IsDeleted = p.IsDeleted
                    })
                    .ToListAsync();

                return Ok(new ApiResponse<IEnumerable<PatientDto>>
                {
                    Success = true,
                    Message = $"Found {totalCount} patients",
                    Data = patients
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Error retrieving patients. Search: {Search}, Page: {Page}, PageSize: {PageSize}",
                    search, page, pageSize);
                
                var isDevelopment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
                return StatusCode(500, new ApiResponse<IEnumerable<PatientDto>>
                {
                    Success = false,
                    Message = $"Error retrieving patients: {ex.Message}",
                    Errors = new List<string> 
                    { 
                        ex.Message,
                        isDevelopment ? ex.StackTrace : null
                    }.Where(e => !string.IsNullOrEmpty(e)).ToList()
                });
            }
        }

        /// <summary>
        /// Get patient by ID
        /// </summary>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(ApiResponse<PatientDto>), 200)]
        [ProducesResponseType(typeof(ApiResponse<PatientDto>), 404)]
        public async Task<IActionResult> GetPatient(long id)
        {
            try
            {
                var patient = await _context.Patients
                    .Include(p => p.Gender)
                    .Include(p => p.City)
                        .ThenInclude(c => c.State)
                    .Include(p => p.Insurance)
                        .ThenInclude(i => i.InsuranceType)
                    .Include(p => p.ComplementaryInsurance)
                        // .ThenInclude(i => i.InsuranceType)
                    .FirstOrDefaultAsync(p => p.PatientId == id && !p.IsDeleted);

                if (patient == null)
                {
                    return NotFound(new ApiResponse<PatientDto>
                    {
                        Success = false,
                        Message = "Patient not found"
                    });
                }

                var patientDto = new PatientDto
                {
                    PatientId = patient.PatientId,
                    PatientCode = patient.PatientCode,
                    FirstName = patient.FirstName,
                    LastName = patient.LastName,
                    PhoneNumber = patient.Phone,
                    Email = patient.Email,
                    DateOfBirth = patient.DateOfBirth.ToDateTime(new TimeOnly(0, 0)),
                    GenderName = patient.Gender?.GenderName,
                    Address = patient.Address,
                    CityName = patient.City?.CityName,
                    StateName = patient.City?.State?.StateName,
                    InsuranceTypeName = patient.Insurance?.InsuranceType?.InsuranceTypeTitle,
                    ComplementaryInsuranceName = patient.ComplementaryInsurance?.InsuranceName,
                    RegistrationDate = patient.CreatedAt,
                    IsDeleted = patient.IsDeleted
                };

                return Ok(new ApiResponse<PatientDto>
                {
                    Success = true,
                    Message = "Patient retrieved successfully",
                    Data = patientDto
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving patient with ID: {PatientId}", id);
                
                var isDevelopment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
                return StatusCode(500, new ApiResponse<PatientDto>
                {
                    Success = false,
                    Message = $"Error retrieving patient: {ex.Message}",
                    Errors = new List<string> 
                    { 
                        ex.Message,
                        isDevelopment ? ex.StackTrace : null
                    }.Where(e => !string.IsNullOrEmpty(e)).ToList()
                });
            }
        }

        /// <summary>
        /// Create a new patient
        /// </summary>
        [HttpPost]
        [ProducesResponseType(typeof(ApiResponse<PatientDto>), 201)]
        [ProducesResponseType(typeof(ApiResponse<PatientDto>), 400)]
        public async Task<IActionResult> CreatePatient([FromBody] CreatePatientDto createDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new ApiResponse<PatientDto>
                {
                    Success = false,
                    Message = "Invalid patient data",
                    Errors = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)).ToList()
                });
            }

            try
            {
                // Check for duplicate phone number
                var existingPatient = await _context.Patients
                    .FirstOrDefaultAsync(p => p.Phone == createDto.PhoneNumber && !p.IsDeleted);

                if (existingPatient != null)
                {
                    return BadRequest(new ApiResponse<PatientDto>
                    {
                        Success = false,
                        Message = "Patient with this phone number already exists"
                    });
                }

                var patient = new Patient
                {
                    FirstName = createDto.FirstName,
                    LastName = createDto.LastName,
                    Phone = createDto.PhoneNumber,
                    NationalCode = createDto.NationalCode ?? "",
                    Email = createDto.Email,
                    DateOfBirth = createDto.DateOfBirth,
                    GenderId = createDto.GenderId,
                    Address = createDto.Address,
                    CityId = createDto.CityId,
                    InsuranceId = createDto.InsuranceId,
                    ComplementaryInsuranceId = createDto.ComplementaryInsuranceId,
                    
                    CreatedAt = DateTime.Now,
                    IsDeleted = false,
                    PatientCode = await GeneratePatientCode()
                };

                var saved = await _registry.Save(patient, createDto.IdentityType, createDto.Reviewed);
                if (saved.Status != RegistryStatus.Ok)
                {
                    return StatusCode(saved.Status switch
                    {
                        RegistryStatus.TooMany => 429,
                        RegistryStatus.InvalidNumber => 400,
                        _ => 409
                    }, new ApiResponse<PatientDto> { Success = false, Message = saved.Message });
                }

                // Load the created patient with navigation properties
                var createdPatient = await _context.Patients
                    .Include(p => p.Gender)
                    .Include(p => p.City)
                        .ThenInclude(c => c.State)
                    .Include(p => p.Insurance)
                        .ThenInclude(i => i.InsuranceType)
                    .FirstOrDefaultAsync(p => p.PatientId == patient.PatientId);

                var patientDto = new PatientDto
                {
                    PatientId = createdPatient.PatientId,
                    PatientCode = createdPatient.PatientCode,
                    FirstName = createdPatient.FirstName,
                    LastName = createdPatient.LastName,
                    PhoneNumber = createdPatient.Phone,
                    Email = createdPatient.Email,
                    DateOfBirth = createdPatient.DateOfBirth.ToDateTime(new TimeOnly(0, 0)),
                    GenderName = createdPatient.Gender?.GenderName,
                    Address = createdPatient.Address,
                    CityName = createdPatient.City?.CityName,
                    StateName = createdPatient.City?.State?.StateName,
                    InsuranceTypeName = createdPatient.Insurance?.InsuranceType.InsuranceTypeTitle,
                    RegistrationDate = createdPatient.CreatedAt,
                    IsDeleted = createdPatient.IsDeleted
                };

                return CreatedAtAction(nameof(GetPatient), new { id = patientDto.PatientId },
                    new ApiResponse<PatientDto>
                    {
                        Success = true,
                        Message = "Patient created successfully",
                        Data = patientDto
                    });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Error creating patient. Data: FirstName={FirstName}, LastName={LastName}, Phone={Phone}",
                    createDto.FirstName, createDto.LastName, createDto.PhoneNumber);
                
                var isDevelopment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
                return StatusCode(500, new ApiResponse<PatientDto>
                {
                    Success = false,
                    Message = $"Error creating patient: {ex.Message}",
                    Errors = new List<string> 
                    { 
                        ex.Message,
                        isDevelopment ? ex.StackTrace : null
                    }.Where(e => !string.IsNullOrEmpty(e)).ToList()
                });
            }
        }

        /// <summary>
        /// Update an existing patient
        /// </summary>
        [HttpPut("{id}")]
        [ProducesResponseType(typeof(ApiResponse<PatientDto>), 200)]
        [ProducesResponseType(typeof(ApiResponse<PatientDto>), 400)]
        [ProducesResponseType(typeof(ApiResponse<PatientDto>), 404)]
        public async Task<IActionResult> UpdatePatient(long id, [FromBody] UpdatePatientDto updateDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new ApiResponse<PatientDto>
                {
                    Success = false,
                    Message = "Invalid patient data",
                    Errors = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage)).ToList()
                });
            }

            try
            {
                var patient = await _context.Patients.FindAsync(id);
                if (patient == null || patient.IsDeleted)
                {
                    return NotFound(new ApiResponse<PatientDto>
                    {
                        Success = false,
                        Message = "Patient not found"
                    });
                }

                // Check for duplicate phone number (excluding current patient)
                var existingPatient = await _context.Patients
                    .FirstOrDefaultAsync(p => p.Phone == updateDto.PhoneNumber &&
                                             p.PatientId != id && !p.IsDeleted);

                if (existingPatient != null)
                {
                    return BadRequest(new ApiResponse<PatientDto>
                    {
                        Success = false,
                        Message = "Another patient with this phone number already exists"
                    });
                }

                // Update patient properties
                patient.FirstName = updateDto.FirstName;
                patient.LastName = updateDto.LastName;
                patient.Phone = updateDto.PhoneNumber;
                patient.Email = updateDto.Email;
                patient.DateOfBirth = updateDto.DateOfBirth;
                patient.GenderId = updateDto.GenderId;
                patient.Address = updateDto.Address;
                patient.CityId = updateDto.CityId;
                patient.InsuranceId = updateDto.InsuranceId;
                patient.ComplementaryInsuranceId = updateDto.ComplementaryInsuranceId;

                var saved = await _registry.Save(patient, null, false);
                if (saved.Status != RegistryStatus.Ok)
                {
                    return StatusCode(saved.Status switch
                    {
                        RegistryStatus.TooMany => 429,
                        RegistryStatus.InvalidNumber => 400,
                        _ => 409
                    }, new ApiResponse<PatientDto> { Success = false, Message = saved.Message });
                }

                // Load updated patient with navigation properties
                var updatedPatient = await _context.Patients
                    .Include(p => p.Gender)
                    .Include(p => p.City)
                        .ThenInclude(c => c.State)
                    .Include(p => p.Insurance)
                        .ThenInclude(i => i.InsuranceType)
                    .FirstOrDefaultAsync(p => p.PatientId == id);

                var patientDto = new PatientDto
                {
                    PatientId = updatedPatient.PatientId,
                    PatientCode = updatedPatient.PatientCode,
                    FirstName = updatedPatient.FirstName,
                    LastName = updatedPatient.LastName,
                    PhoneNumber = updatedPatient.Phone,
                    Email = updatedPatient.Email,
                    DateOfBirth = updatedPatient.DateOfBirth.ToDateTime(new TimeOnly(0, 0)),
                    GenderName = updatedPatient.Gender?.GenderName,
                    Address = updatedPatient.Address,
                    CityName = updatedPatient.City?.CityName,
                    StateName = updatedPatient.State?.StateName,
                    InsuranceTypeName = updatedPatient.Insurance?.InsuranceType?.InsuranceTypeTitle,
                    RegistrationDate = updatedPatient.CreatedAt,
                    IsDeleted = updatedPatient.IsDeleted
                };

                return Ok(new ApiResponse<PatientDto>
                {
                    Success = true,
                    Message = "Patient updated successfully",
                    Data = patientDto
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Error updating patient with ID: {PatientId}. Data: FirstName={FirstName}, LastName={LastName}, Phone={Phone}",
                    id, updateDto.FirstName, updateDto.LastName, updateDto.PhoneNumber);
                
                var isDevelopment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
                return StatusCode(500, new ApiResponse<PatientDto>
                {
                    Success = false,
                    Message = $"Error updating patient: {ex.Message}",
                    Errors = new List<string> 
                    { 
                        ex.Message,
                        isDevelopment ? ex.StackTrace : null
                    }.Where(e => !string.IsNullOrEmpty(e)).ToList()
                });
            }
        }

        /// <summary>
        /// Delete a patient (soft delete)
        /// </summary>
        [HttpDelete("{id}")]
        [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
        [ProducesResponseType(typeof(ApiResponse<bool>), 404)]
        public async Task<IActionResult> DeletePatient(long id)
        {
            try
            {
                var patient = await _context.Patients.FindAsync(id);
                if (patient == null || patient.IsDeleted)
                {
                    return NotFound(new ApiResponse<bool>
                    {
                        Success = false,
                        Message = "Patient not found"
                    });
                }

                patient.IsDeleted = true;
                await _context.SaveChangesAsync();

                return Ok(new ApiResponse<bool>
                {
                    Success = true,
                    Message = "Patient deleted successfully",
                    Data = true
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting patient with ID: {PatientId}", id);
                
                var isDevelopment = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
                return StatusCode(500, new ApiResponse<bool>
                {
                    Success = false,
                    Message = $"Error deleting patient: {ex.Message}",
                    Errors = new List<string> 
                    { 
                        ex.Message,
                        isDevelopment ? ex.StackTrace : null
                    }.Where(e => !string.IsNullOrEmpty(e)).ToList()
                });
            }
        }

        /// <summary>
        /// Generate a unique patient code
        /// </summary>
        /// <summary>
        /// Finds a patient of the platform by a complete national code or passport number. Only
        /// basic information is returned. Lookups are logged and limited.
        /// </summary>
        [HttpPost("lookup")]
        public async Task<IActionResult> LookupPatient([FromBody] PatientLookupDto lookup)
        {
            var result = await _registry.Lookup(lookup.IdentityType, lookup.IdentityNumber);
            return result.Status switch
            {
                RegistryStatus.Review => Ok(new ApiResponse<PersonDto> { Success = true, Data = PersonDto.From(result.Person!) }),
                RegistryStatus.AlreadyHere => Conflict(new ApiResponse<PersonDto> { Success = false, Message = result.Message }),
                RegistryStatus.NotFound => NotFound(new ApiResponse<PersonDto> { Success = false, Message = result.Message }),
                RegistryStatus.TooMany => StatusCode(429, new ApiResponse<PersonDto> { Success = false, Message = result.Message }),
                _ => BadRequest(new ApiResponse<PersonDto> { Success = false, Message = result.Message })
            };
        }

        private async Task<string> GeneratePatientCode()
        {
            var year = DateTime.Now.Year;
            var count = await _context.Patients.CountAsync(p => p.CreatedAt.Year == year) + 1;
            return $"P{year:D4}{count:D4}";
        }
    }
}
