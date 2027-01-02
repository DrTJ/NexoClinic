using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RoyaClinic.Website.Services
{
    public class AppointmentService
    {
        private readonly ClinicDataContext _context;
        private readonly AuditService _auditService;

        public AppointmentService(ClinicDataContext context, AuditService auditService)
        {
            _context = context;
            _auditService = auditService;
        }

        /// <summary>Appointments that take up their time, and overlap this period.</summary>
        private IQueryable<Appointment> Overlapping(DateTime start, DateTime end, long? exclude) => _context.Appointments.Where(a =>
            a.AppointmentStatusId != Controllers.AppointmentStatus.Cancelled_4 && a.AppointmentStatusId != Controllers.AppointmentStatus.NoShow_5
            && a.StartTime < end && start < a.EndTime && (exclude == null || a.AppointmentId != exclude));

        public async Task<bool> IsRoomAvailable(long roomId, DateTime start, int durationMinutes = 60, long? excludeAppointmentId = null) =>
            !await Overlapping(start, start.AddMinutes(durationMinutes), excludeAppointmentId).AnyAsync(a => a.RoomId == roomId);

        public async Task<bool> IsEmployeeAvailable(long employeeId, DateTime start, int durationMinutes = 60, long? excludeAppointmentId = null) =>
            !await Overlapping(start, start.AddMinutes(durationMinutes), excludeAppointmentId).AnyAsync(a => a.EmployeeId == employeeId);

        /// <summary>Times on a day when both the practitioner and the room are free, every half hour from 8 to 21.</summary>
        public async Task<List<TimeOnly>> FreeTimes(DateTime day, long employeeId, long roomId, int durationMinutes, long? excludeAppointmentId = null)
        {
            var (open, close) = (day.Date.AddHours(8), day.Date.AddHours(21));
            var busy = await Overlapping(open, close, excludeAppointmentId).Where(a => a.EmployeeId == employeeId || a.RoomId == roomId)
                .Select(a => new { a.StartTime, a.EndTime }).ToListAsync();
            var free = new List<TimeOnly>();
            for (var start = open; start.AddMinutes(durationMinutes) <= close; start = start.AddMinutes(30))
            {
                if (start > DateTime.Now && !busy.Any(b => b.StartTime < start.AddMinutes(durationMinutes) && start < b.EndTime))
                {
                    free.Add(TimeOnly.FromDateTime(start));
                }
            }
            return free;
        }

        /// <summary>
        /// Fills in the values every booking needs: the end time, from the service duration,
        /// and the clinic branch, from the room.
        /// </summary>
        public async Task ApplyBookingDetails(Appointment appointment)
        {
            var service = await _context.Services.FindAsync(appointment.ServiceId)
                ?? throw new ArgumentException("Service not found.");

            appointment.EndTime = appointment.StartTime.AddMinutes(
                service.Duration > 0 ? service.Duration : DefaultDurationMinutes);

            appointment.ClinicBranchId = await _context.Rooms
                .Where(r => r.RoomId == appointment.RoomId)
                .Select(r => (int?)r.Department.ClinicBranchId)
                .FirstOrDefaultAsync()
                ?? throw new ArgumentException("Room not found.");
        }

        private const int DefaultDurationMinutes = 60;

        /// <summary>
        /// Detects scheduling conflicts for an appointment
        /// </summary>
        /// <param name="appointment">The appointment to check for conflicts</param>
        /// <returns>List of conflict messages</returns>
        public async Task<List<string>> DetectConflicts(Appointment appointment)
        {
            var conflicts = new List<string>();

            // Get appointment duration from service
            var service = await _context.Services.FindAsync(appointment.ServiceId);
            var durationMinutes = service?.Duration > 0 ? service.Duration : DefaultDurationMinutes;

            // Check employee availability
            if (!await IsEmployeeAvailable(appointment.EmployeeId, appointment.StartTime, durationMinutes, appointment.AppointmentId))
            {
                var employee = await _context.Employees.FindAsync(appointment.EmployeeId);
                conflicts.Add($"{employee?.FirstName} {employee?.LastName} در این ساعت نوبت دیگری دارد.");
            }

            // Check room availability if room is specified
            if (appointment.RoomId > 0)
            {
                if (!await IsRoomAvailable(appointment.RoomId, appointment.StartTime, durationMinutes, appointment.AppointmentId))
                {
                    var room = await _context.Rooms.FindAsync(appointment.RoomId);
                    conflicts.Add($"{room?.RoomTitle} در این ساعت پر است.");
                }
            }

            return conflicts;
        }

        /// <summary>
        /// Creates recurring appointments based on a pattern
        /// </summary>
        /// <param name="baseAppointment">The base appointment to duplicate</param>
        /// <param name="recurrence">The recurrence pattern</param>
        /// <param name="createdBy">User creating the recurring appointments</param>
        /// <returns>List of created appointment IDs</returns>
        public async Task<List<long>> CreateRecurringAppointments(Appointment baseAppointment, AppointmentRecurrence recurrence, long createdBy)
        {
            if (!recurrence.EndDate.HasValue && !recurrence.Occurrences.HasValue)
                throw new ArgumentException("A recurring appointment needs an end date or a number of occurrences.");
            if (recurrence.Interval < 1)
                throw new ArgumentException("The recurrence interval must be at least 1.");

            var createdAppointmentIds = new List<long>();
            var currentDate = baseAppointment.StartTime;
            // Without an end date, stop after five years even if conflicts keep skipping dates.
            var endDate = (recurrence.EndDate ?? DateOnly.FromDateTime(currentDate).AddYears(5)).ToDateTime(new TimeOnly(23, 59));
            var occurrencesCreated = 0;

            // Create the recurrence record
            recurrence.BaseAppointmentId = baseAppointment.AppointmentId;
            recurrence.CreatedBy = createdBy;
            _context.AppointmentRecurrences.Add(recurrence);
            await _context.SaveChangesAsync();

            // Audit log: Recurring appointment pattern created
            await _auditService.LogEntityChange("AppointmentRecurrence", recurrence.AppointmentRecurrenceId.ToString(), "Create",
                null, $"Recurring pattern created for appointment {baseAppointment.AppointmentId}", "AppointmentRecurrences");

            while (currentDate <= endDate && (!recurrence.Occurrences.HasValue || occurrencesCreated < recurrence.Occurrences.Value))
            {
                currentDate = GetNextOccurrenceDate(currentDate, recurrence);

                if (currentDate > endDate || (recurrence.Occurrences.HasValue && occurrencesCreated >= recurrence.Occurrences.Value))
                    break;

                // Create new appointment
                var newAppointment = new Appointment
                {
                    PatientId = baseAppointment.PatientId,
                    EmployeeId = baseAppointment.EmployeeId,
                    ServiceId = baseAppointment.ServiceId,
                    RoomId = baseAppointment.RoomId,
                    StartTime = currentDate,
                    AppointmentStatusId = Controllers.AppointmentStatus.Scheduled_3,
                    PatientNotes = baseAppointment.PatientNotes,
                    ClinicalNotes = baseAppointment.ClinicalNotes,
                    TreatmentNotes = baseAppointment.TreatmentNotes,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = createdBy,
                    RecurrenceParentId = baseAppointment.AppointmentId
                };

                await ApplyBookingDetails(newAppointment);

                // Check for conflicts before creating
                var conflicts = await DetectConflicts(newAppointment);
                if (conflicts.Any())
                {
                    // Skip this occurrence if there are conflicts
                    continue;
                }

                _context.Appointments.Add(newAppointment);
                await _context.SaveChangesAsync();

                createdAppointmentIds.Add(newAppointment.AppointmentId);
                occurrencesCreated++;
            }

            return createdAppointmentIds;
        }

        /// <summary>
        /// Calculates the next occurrence date based on recurrence pattern
        /// </summary>
        private DateTime GetNextOccurrenceDate(DateTime currentDate, AppointmentRecurrence recurrence)
        {
            return recurrence.RecurrencePattern.ToLower() switch
            {
                "daily" => currentDate.AddDays(recurrence.Interval),
                "weekly" => currentDate.AddDays(7 * recurrence.Interval),
                "monthly" => currentDate.AddMonths(recurrence.Interval),
                _ => currentDate.AddDays(1)
            };
        }

        /// <summary>
        /// Adds a patient to the waitlist
        /// </summary>
        /// <param name="waitlist">The waitlist entry to add</param>
        /// <returns>The created waitlist entry</returns>
        public async Task<Waitlist> AddToWaitlist(Waitlist waitlist)
        {
            // Set default expiration if not provided
            if (!waitlist.ExpiresAt.HasValue)
            {
                waitlist.ExpiresAt = DateTime.UtcNow.AddDays(30);
            }

            _context.Waitlists.Add(waitlist);
            await _context.SaveChangesAsync();

            // Audit log: Patient added to waitlist
            await _auditService.LogEntityChange("Waitlist", waitlist.WaitlistId.ToString(), "Create",
                null, $"Patient {waitlist.PatientId} added to waitlist for service {waitlist.ServiceId}", "Waitlists");

            return waitlist;
        }

        /// <summary>
        /// Finds available slots from the waitlist and creates appointments
        /// </summary>
        /// <param name="maxSlots">Maximum number of slots to fill</param>
        /// <returns>List of created appointment IDs</returns>
        public async Task<List<long>> ProcessWaitlist(int maxSlots = 10)
        {
            var createdAppointmentIds = new List<long>();

            // Get active waitlist entries ordered by priority and date added
            var waitlistEntries = await _context.Waitlists
                .Where(w => w.Status == "Active" && w.ExpiresAt > DateTime.UtcNow)
                .Include(w => w.Patient)
                .Include(w => w.Service)
                .OrderByDescending(w => w.Priority)
                .ThenBy(w => w.AddedAt)
                .Take(maxSlots * 2) // Get more to account for conflicts
                .ToListAsync();

            foreach (var waitlistEntry in waitlistEntries)
            {
                if (createdAppointmentIds.Count >= maxSlots)
                    break;

                // Try to find an available slot
                var appointment = await FindAvailableSlotForWaitlist(waitlistEntry);
                if (appointment != null)
                {
                    appointment.WaitlistId = waitlistEntry.WaitlistId;
                    await ApplyBookingDetails(appointment);
                    _context.Appointments.Add(appointment);
                    await _context.SaveChangesAsync();

                    // Update waitlist entry
                    waitlistEntry.Status = "Booked";
                    waitlistEntry.BookedAt = DateTime.UtcNow;
                    await _context.SaveChangesAsync();

                    createdAppointmentIds.Add(appointment.AppointmentId);
                }
            }

            return createdAppointmentIds;
        }

        /// <summary>
        /// Finds an available appointment slot for a waitlist entry
        /// </summary>
        private async Task<Appointment?> FindAvailableSlotForWaitlist(Waitlist waitlistEntry)
        {
            // Define search window (next 30 days)
            var startDate = DateOnly.FromDateTime(DateTime.Today);
            var endDate = startDate.AddDays(30);

            // Get service duration
            var service = await _context.Services.FindAsync(waitlistEntry.ServiceId);
            var durationMinutes = service?.Duration ?? 60;

            // Get all employees who provide this service (in the same department)
            var availableEmployees = await _context.Employees
                .Where(e => e.IsActive && e.DepartmentId == waitlistEntry.Service.DepartmentId)
                .ToListAsync();

            // Try different time slots
            var timeSlots = new[] { new TimeOnly(9, 0), new TimeOnly(10, 0), new TimeOnly(11, 0),
                                   new TimeOnly(14, 0), new TimeOnly(15, 0), new TimeOnly(16, 0) };

            foreach (var employee in availableEmployees)
            {
                for (var date = startDate; date <= endDate; date = date.AddDays(1))
                {
                    foreach (var timeSlot in timeSlots)
                    {
                        var datetime = date.ToDateTime(timeSlot);
                        // Check if employee is available
                        if (await IsEmployeeAvailable(employee.EmployeeId, datetime, durationMinutes))
                        {
                            // Find available room
                            var availableRoom = await FindAvailableRoom(datetime, durationMinutes);
                            if (availableRoom.HasValue)
                            {
                                return new Appointment
                                {
                                    PatientId = waitlistEntry.PatientId,
                                    EmployeeId = employee.EmployeeId,
                                    ServiceId = waitlistEntry.ServiceId,
                                    RoomId = availableRoom.Value,
                                    StartTime = date.ToDateTime(timeSlot),
                                    AppointmentStatusId = Controllers.AppointmentStatus.Scheduled_3,
                                    ClinicalNotes = $"Auto-booked from waitlist (Priority: {waitlistEntry.Priority})",
                                    CreatedAt = DateTime.UtcNow,
                                    CreatedBy = 1 // System user
                                };
                            }
                        }
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Finds an available room for the given date and time
        /// </summary>
        private async Task<long?> FindAvailableRoom(DateTime dateTime, int durationMinutes = 60)
        {
            var rooms = await _context.Rooms.Where(r => r.IsActive).ToListAsync();

            foreach (var room in rooms)
            {
                if (await IsRoomAvailable(room.RoomId, dateTime, durationMinutes))
                {
                    return room.RoomId;
                }
            }

            return null;
        }

        /// <summary>
        /// Marks an appointment as no-show and records the reason
        /// </summary>
        /// <param name="appointmentId">The appointment ID</param>
        /// <param name="noShowReasonId">The reason for no-show</param>
        /// <param name="updatedBy">User marking as no-show</param>
        public async Task MarkAsNoShow(long appointmentId, int noShowReasonId, long updatedBy)
        {
            var appointment = await _context.Appointments
                .Include(a => a.AppointmentStatus)
                .FirstOrDefaultAsync(a => a.AppointmentId == appointmentId);
            if (appointment == null)
            {
                throw new ArgumentException("Appointment not found.");
            }

            var oldStatus = appointment.AppointmentStatus?.AppointmentStatusTitle_En;
            appointment.AppointmentStatusId = Controllers.AppointmentStatus.NoShow_5;
            appointment.NoShowReasonId = noShowReasonId;
            appointment.UpdatedAt = DateTime.UtcNow;
            appointment.UpdatedBy = updatedBy;

            await _context.SaveChangesAsync();

            // Audit log: Appointment marked as no-show
            await _auditService.LogEntityChange("Appointment", appointment.AppointmentId.ToString(), "Update",
                $"Status: {oldStatus}", $"Status: NoShow, ReasonId: {noShowReasonId}", "Appointments");
        }

        /// <summary>Moves an appointment. Returns why it cannot be moved, or nothing if it was.</summary>
        public async Task<List<string>> Reschedule(Appointment appointment, DateTime start, long roomId, long updatedBy)
        {
            var problems = new List<string>();
            if (appointment.AppointmentStatusId == Controllers.AppointmentStatus.Completed_2)
            {
                problems.Add("این نوبت انجام شده است و زمان آن تغییر نمی‌کند.");
            }
            if (start < DateTime.Now)
            {
                problems.Add("زمان جدید گذشته است.");
            }
            if (!await _context.Rooms.AnyAsync(r => r.RoomId == roomId && (r.IsActive || r.RoomId == appointment.RoomId)))
            {
                problems.Add("اتاق را انتخاب کنید.");
            }
            if (problems.Count > 0)
            {
                return problems;
            }
            var moved = new Appointment
            {
                AppointmentId = appointment.AppointmentId, EmployeeId = appointment.EmployeeId, ServiceId = appointment.ServiceId, RoomId = roomId, StartTime = start
            };
            problems = await DetectConflicts(moved);
            if (problems.Count > 0)
            {
                return problems;
            }

            var before = $"{appointment.StartTime:yyyy-MM-dd HH:mm}, room {appointment.RoomId}";
            (appointment.StartTime, appointment.RoomId) = (start, roomId);
            await ApplyBookingDetails(appointment);
            // A cancelled or missed appointment with a new time is planned again.
            if (appointment.AppointmentStatusId is Controllers.AppointmentStatus.Cancelled_4 or Controllers.AppointmentStatus.NoShow_5)
            {
                (appointment.AppointmentStatusId, appointment.NoShowReasonId) = (Controllers.AppointmentStatus.Scheduled_3, null);
            }
            // The patient needs a reminder of the new time.
            (appointment.ReminderSent, appointment.ReminderSentAt) = (false, null);
            (appointment.UpdatedAt, appointment.UpdatedBy) = (DateTime.UtcNow, updatedBy);
            await _context.SaveChangesAsync();
            await _auditService.LogEntityChange("Appointment", appointment.AppointmentId.ToString(), "Update", before, $"{start:yyyy-MM-dd HH:mm}, room {roomId}", "Appointments");
            return problems;
        }

        /// <summary>
        /// Gets available time slots for a specific employee and date
        /// </summary>
        /// <param name="employeeId">The employee ID</param>
        /// <param name="dateTime">The date to check</param>
        /// <param name="durationMinutes">The duration in minutes</param>
        /// <returns>List of available time slots</returns>
        public async Task<List<TimeOnly>> GetAvailableTimeSlots(long employeeId, DateTime dateTime, int durationMinutes = 60)
        {
            var availableSlots = new List<TimeOnly>();
            var timeSlots = new[] { new TimeOnly(9, 0), new TimeOnly(10, 0), new TimeOnly(11, 0),
                                   new TimeOnly(14, 0), new TimeOnly(15, 0), new TimeOnly(16, 0) };

            foreach (var timeSlot in timeSlots)
            {
                var datetimeSlot = dateTime.Date.Add(timeSlot.ToTimeSpan());
                if (await IsEmployeeAvailable(employeeId, datetimeSlot, durationMinutes))
                {
                    availableSlots.Add(timeSlot);
                }
            }

            return availableSlots;
        }

        /// <summary>
        /// Gets available rooms for a specific date and time
        /// </summary>
        /// <param name="appointmentDateTime">The date and time to check</param>
        /// <param name="durationMinutes">The duration in minutes</param>
        /// <returns>List of available room IDs</returns>
        public async Task<List<long>> GetAvailableRooms(DateTime appointmentDateTime, int durationMinutes = 60)
        {
            var availableRooms = new List<long>();
            var rooms = await _context.Rooms.Where(r => r.IsActive).ToListAsync();

            foreach (var room in rooms)
            {
                if (await IsRoomAvailable(room.RoomId, appointmentDateTime, durationMinutes))
                {
                    availableRooms.Add(room.RoomId);
                }
            }

            return availableRooms;
        }
    }
}
