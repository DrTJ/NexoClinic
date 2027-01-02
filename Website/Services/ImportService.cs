using CsvHelper;
using CsvHelper.Configuration;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Helpers;
using System.Globalization;
using System.Text;

namespace RoyaClinic.Website.Services
{
    public class ImportService
    {
        private readonly ClinicDataContext _context;

        public ImportService(ClinicDataContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Validates and imports patients from CSV file
        /// </summary>
        public async Task<ImportResult> ImportPatientsFromCsv(Stream csvStream, bool validateOnly = false)
        {
            var result = new ImportResult();
            var patientsToImport = new List<Patient>();

            try
            {
                using var reader = new StreamReader(csvStream, Encoding.UTF8);
                using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
                {
                    HeaderValidated = null,
                    MissingFieldFound = null,
                    BadDataFound = null
                });

                // Read CSV records
                var records = csv.GetRecords<PatientCsvRecord>().ToList();

                // Validate and prepare data
                foreach (var record in records)
                {
                    result.TotalRecords++;

                    var validationResult = await ValidatePatientRecord(record);
                    if (!validationResult.IsValid)
                    {
                        result.Errors.Add(new ImportError
                        {
                            RowNumber = result.TotalRecords,
                            Field = validationResult.Field,
                            Message = validationResult.Message
                        });
                        result.InvalidRecords++;
                        continue;
                    }

                    if (!validateOnly)
                    {
                        var patient = await CreatePatientFromRecord(record);
                        patientsToImport.Add(patient);
                    }

                    result.ValidRecords++;
                }

                // Import data if not validation only and no errors
                if (!validateOnly && result.Errors.Count == 0)
                {
                    await _context.Patients.AddRangeAsync(patientsToImport);
                    await _context.SaveChangesAsync();
                    result.SuccessfulImports = patientsToImport.Count;
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add(new ImportError
                {
                    RowNumber = 0,
                    Field = "File",
                    Message = $"Error processing CSV file: {ex.Message}"
                });
            }

            return result;
        }

        /// <summary>
        /// Validates and imports appointments from CSV file
        /// </summary>
        public async Task<ImportResult> ImportAppointmentsFromCsv(Stream csvStream, bool validateOnly = false)
        {
            var result = new ImportResult();
            var appointmentsToImport = new List<Appointment>();

            try
            {
                using var reader = new StreamReader(csvStream, Encoding.UTF8);
                using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
                {
                    HeaderValidated = null,
                    MissingFieldFound = null,
                    BadDataFound = null
                });

                var records = csv.GetRecords<AppointmentCsvRecord>().ToList();

                foreach (var record in records)
                {
                    result.TotalRecords++;

                    var validationResult = await ValidateAppointmentRecord(record);
                    if (!validationResult.IsValid)
                    {
                        result.Errors.Add(new ImportError
                        {
                            RowNumber = result.TotalRecords,
                            Field = validationResult.Field,
                            Message = validationResult.Message
                        });
                        result.InvalidRecords++;
                        continue;
                    }

                    if (!validateOnly)
                    {
                        var appointment = await CreateAppointmentFromRecord(record);
                        appointmentsToImport.Add(appointment);
                    }

                    result.ValidRecords++;
                }

                if (!validateOnly && result.Errors.Count == 0)
                {
                    await _context.Appointments.AddRangeAsync(appointmentsToImport);
                    await _context.SaveChangesAsync();
                    result.SuccessfulImports = appointmentsToImport.Count;
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add(new ImportError
                {
                    RowNumber = 0,
                    Field = "File",
                    Message = $"Error processing CSV file: {ex.Message}"
                });
            }

            return result;
        }

        /// <summary>
        /// Validates a patient CSV record
        /// </summary>
        private async Task<ValidationResult> ValidatePatientRecord(PatientCsvRecord record)
        {
            // Required fields validation
            if (string.IsNullOrWhiteSpace(record.FirstName))
                return new ValidationResult { IsValid = false, Field = "FirstName", Message = "First name is required" };

            if (string.IsNullOrWhiteSpace(record.LastName))
                return new ValidationResult { IsValid = false, Field = "LastName", Message = "Last name is required" };

            if (string.IsNullOrWhiteSpace(record.PhoneNumber))
                return new ValidationResult { IsValid = false, Field = "PhoneNumber", Message = "Phone number is required" };

            // Email validation
            if (!string.IsNullOrWhiteSpace(record.Email) && !IsValidEmail(record.Email))
                return new ValidationResult { IsValid = false, Field = "Email", Message = "Invalid email format" };

            // Date of birth validation
            if (!string.IsNullOrWhiteSpace(record.DateOfBirth))
            {
                if (!DateTime.TryParse(record.DateOfBirth, out var dob))
                    return new ValidationResult { IsValid = false, Field = "DateOfBirth", Message = "Invalid date format" };

                if (dob > DateTime.Now)
                    return new ValidationResult { IsValid = false, Field = "DateOfBirth", Message = "Date of birth cannot be in the future" };
            }

            // Check for duplicate phone number
            var existingPatient = await _context.Patients
                .FirstOrDefaultAsync(p => p.Phone == record.PhoneNumber && !p.IsDeleted);

            if (existingPatient != null)
                return new ValidationResult { IsValid = false, Field = "PhoneNumber", Message = "Patient with this phone number already exists" };

            // Validate gender if provided
            if (!string.IsNullOrWhiteSpace(record.Gender))
            {
                var gender = await _context.Genders
                    .FirstOrDefaultAsync(g => g.GenderName.ToLower() == record.Gender.ToLower());

                if (gender == null)
                    return new ValidationResult { IsValid = false, Field = "Gender", Message = "Invalid gender value" };
            }

            return new ValidationResult { IsValid = true };
        }

        /// <summary>
        /// Validates an appointment CSV record
        /// </summary>
        private async Task<ValidationResult> ValidateAppointmentRecord(AppointmentCsvRecord record)
        {
            // Required fields validation
            if (string.IsNullOrWhiteSpace(record.PatientPhone))
                return new ValidationResult { IsValid = false, Field = "PatientPhone", Message = "Patient phone is required" };

            if (string.IsNullOrWhiteSpace(record.ServiceName))
                return new ValidationResult { IsValid = false, Field = "ServiceName", Message = "Service name is required" };

            if (string.IsNullOrWhiteSpace(record.StartTime))
                return new ValidationResult { IsValid = false, Field = "StartTime", Message = "Start time is required" };

            // Validate patient exists
            var patient = await _context.Patients
                .FirstOrDefaultAsync(p => p.Phone == record.PatientPhone && !p.IsDeleted);

            if (patient == null)
                return new ValidationResult { IsValid = false, Field = "PatientPhone", Message = "Patient not found" };

            // Validate service exists
            var service = await _context.Services
                .FirstOrDefaultAsync(s => s.Name.ToLower() == record.ServiceName.ToLower() && s.IsActive);

            if (service == null)
                return new ValidationResult { IsValid = false, Field = "ServiceName", Message = "Service not found or inactive" };

            // Validate start time
            if (!DateTime.TryParse(record.StartTime, out var startTime))
                return new ValidationResult { IsValid = false, Field = "StartTime", Message = "Invalid start time format" };

            if (startTime <= DateTime.Now)
                return new ValidationResult { IsValid = false, Field = "StartTime", Message = "Start time must be in the future" };

            // Validate practitioner if provided
            if (!string.IsNullOrWhiteSpace(record.PractitionerName))
            {
                var names = record.PractitionerName.Split(' ', 2);
                var practitioner = await _context.Employees
                    .FirstOrDefaultAsync(e => e.FirstName.ToLower() == names[0].ToLower() &&
                                             e.LastName.ToLower() == (names.Length > 1 ? names[1].ToLower() : ""));

                if (practitioner == null)
                    return new ValidationResult { IsValid = false, Field = "PractitionerName", Message = "Practitioner not found" };
            }

            // Validate room if provided
            if (!string.IsNullOrWhiteSpace(record.RoomName))
            {
                var room = await _context.Rooms
                    .FirstOrDefaultAsync(r => r.RoomTitle.ToLower() == record.RoomName.ToLower() && r.IsActive);

                if (room == null)
                    return new ValidationResult { IsValid = false, Field = "RoomName", Message = "Room not found or inactive" };
            }

            return new ValidationResult { IsValid = true };
        }

        /// <summary>
        /// Creates a patient entity from CSV record
        /// </summary>
        private async Task<Patient> CreatePatientFromRecord(PatientCsvRecord record)
        {
            var patient = new Patient
            {
                FirstName = record.FirstName.Trim(),
                LastName = record.LastName.Trim(),
                Phone = record.PhoneNumber.Trim(),
                Email = record.Email?.Trim() ?? "",
                PatientCode = "",
                NationalCode = "",
                DateOfBirthShamsi = "",
                Notes = "",
                EmergencyContact = "",
                EmergencyPhone = "",
                Address = string.IsNullOrWhiteSpace(record.Address) ? null : record.Address.Trim(),
                CreatedAt = DateTime.Now,
                IsDeleted = false
            };

            // Set date of birth
            if (!string.IsNullOrWhiteSpace(record.DateOfBirth) && DateTime.TryParse(record.DateOfBirth, out var dob))
            {
                patient.DateOfBirth = dob.ToDateOnly();
            }

            // Set gender
            if (!string.IsNullOrWhiteSpace(record.Gender))
            {
                var gender = await _context.Genders
                    .FirstOrDefaultAsync(g => g.GenderName.ToLower() == record.Gender.ToLower());
                if (gender != null)
                {
                    patient.GenderId = gender.GenderId;
                }
            }

            // Set city/state if provided
            if (!string.IsNullOrWhiteSpace(record.City))
            {
                var city = await _context.Cities
                    .FirstOrDefaultAsync(c => c.CityName.ToLower() == record.City.ToLower());
                if (city != null)
                {
                    patient.CityId = city.CityId;
                    patient.StateId = city.StateId;
                }
            }

            return patient;
        }

        /// <summary>
        /// Creates an appointment entity from CSV record
        /// </summary>
        private async Task<Appointment> CreateAppointmentFromRecord(AppointmentCsvRecord record)
        {
            var patient = await _context.Patients
                .FirstAsync(p => p.Phone == record.PatientPhone && !p.IsDeleted);

            var service = await _context.Services
                .FirstAsync(s => s.Name.ToLower() == record.ServiceName.ToLower() && s.IsActive);

            var startTime = DateTime.Parse(record.StartTime);
            var endTime = startTime.AddMinutes(service.Duration);

            var appointment = new Appointment
            {
                PatientId = patient.PatientId,
                ServiceId = service.ServiceId,
                StartTime = startTime,
                EndTime = endTime,
                CreatedAt = DateTime.Now,
                AppointmentStatusId = Controllers.AppointmentStatus.Scheduled_3,
                PatientNotes = string.IsNullOrWhiteSpace(record.Notes) ? null : record.Notes.Trim()
            };

            // Set practitioner if provided
            if (!string.IsNullOrWhiteSpace(record.PractitionerName))
            {
                var names = record.PractitionerName.Split(' ', 2);
                var practitioner = await _context.Employees
                    .FirstOrDefaultAsync(e => e.FirstName.ToLower() == names[0].ToLower() &&
                                             e.LastName.ToLower() == (names.Length > 1 ? names[1].ToLower() : ""));

                if (practitioner != null)
                {
                    appointment.EmployeeId = practitioner.EmployeeId;
                }
            }

            // Set room if provided
            if (!string.IsNullOrWhiteSpace(record.RoomName))
            {
                var room = await _context.Rooms
                    .FirstOrDefaultAsync(r => r.RoomTitle.ToLower() == record.RoomName.ToLower() && r.IsActive);

                if (room != null)
                {
                    appointment.RoomId = room.RoomId;
                }
            }

            return appointment;
        }

        /// <summary>
        /// Checks if email is valid
        /// </summary>
        private bool IsValidEmail(string email)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// CSV record for patient import
        /// </summary>
        public class PatientCsvRecord
        {
            public string FirstName { get; set; } = string.Empty;
            public string LastName { get; set; } = string.Empty;
            public string PhoneNumber { get; set; } = string.Empty;
            public string? Email { get; set; }
            public string? DateOfBirth { get; set; }
            public string? Gender { get; set; }
            public string? Address { get; set; }
            public string? City { get; set; }
        }

        /// <summary>
        /// CSV record for appointment import
        /// </summary>
        public class AppointmentCsvRecord
        {
            public string PatientPhone { get; set; } = string.Empty;
            public string ServiceName { get; set; } = string.Empty;
            public string StartTime { get; set; } = string.Empty;
            public string? PractitionerName { get; set; }
            public string? RoomName { get; set; }
            public string? Notes { get; set; }
        }

        /// <summary>
        /// Import result
        /// </summary>
        public class ImportResult
        {
            public int TotalRecords { get; set; }
            public int ValidRecords { get; set; }
            public int InvalidRecords { get; set; }
            public int SuccessfulImports { get; set; }
            public List<ImportError> Errors { get; set; } = new List<ImportError>();
        }

        /// <summary>
        /// Import error details
        /// </summary>
        public class ImportError
        {
            public int RowNumber { get; set; }
            public string Field { get; set; } = string.Empty;
            public string Message { get; set; } = string.Empty;
        }

        /// <summary>
        /// Validation result
        /// </summary>
        private class ValidationResult
        {
            public bool IsValid { get; set; }
            public string Field { get; set; } = string.Empty;
            public string Message { get; set; } = string.Empty;
        }
    }
}
