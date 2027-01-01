using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Services;

public class AppointmentServiceTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<AuditService> _mockAuditService;
    private readonly AppointmentService _service;

    public AppointmentServiceTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockAuditService = new Mock<AuditService>(_context, Mock.Of<Microsoft.AspNetCore.Http.IHttpContextAccessor>());
        _service = new AppointmentService(_context, _mockAuditService.Object);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region IsRoomAvailable Tests

    [Fact]
    public async Task IsRoomAvailable_ReturnsTrue_WhenRoomIsFree()
    {
        // Arrange
        var room = TestDataBuilder.CreateRoom();
        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();

        var appointmentDateTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);

        // Act
        var result = await _service.IsRoomAvailable(room.RoomId, appointmentDateTime, 60);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsRoomAvailable_ReturnsFalse_WhenRoomHasOverlappingAppointment()
    {
        // Arrange
        var room = TestDataBuilder.CreateRoom();
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        
        _context.Rooms.Add(room);
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var existingAppointmentTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
        var existingAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = existingAppointmentTime;
            a.EndTime = existingAppointmentTime.AddHours(1);
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(existingAppointment);
        await _context.SaveChangesAsync();

        // Try to book overlapping time
        var newAppointmentTime = existingAppointmentTime.AddMinutes(30);

        // Act
        var result = await _service.IsRoomAvailable(room.RoomId, newAppointmentTime, 60);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsRoomAvailable_ReturnsTrue_WhenOverlappingAppointmentIsCancelled()
    {
        // Arrange
        var room = TestDataBuilder.CreateRoom();
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        
        _context.Rooms.Add(room);
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var existingAppointmentTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
        var existingAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = existingAppointmentTime;
            a.EndTime = existingAppointmentTime.AddHours(1);
            a.AppointmentStatusId = AppointmentStatus.Cancelled_4;
        });
        _context.Appointments.Add(existingAppointment);
        await _context.SaveChangesAsync();

        // Try to book overlapping time
        var newAppointmentTime = existingAppointmentTime.AddMinutes(30);

        // Act
        var result = await _service.IsRoomAvailable(room.RoomId, newAppointmentTime, 60);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsRoomAvailable_ReturnsTrue_WhenOverlappingAppointmentIsNoShow()
    {
        // Arrange
        var room = TestDataBuilder.CreateRoom();
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        
        _context.Rooms.Add(room);
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var existingAppointmentTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
        var existingAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = existingAppointmentTime;
            a.EndTime = existingAppointmentTime.AddHours(1);
            a.AppointmentStatusId = AppointmentStatus.NoShow_5;
        });
        _context.Appointments.Add(existingAppointment);
        await _context.SaveChangesAsync();

        // Try to book overlapping time
        var newAppointmentTime = existingAppointmentTime.AddMinutes(30);

        // Act
        var result = await _service.IsRoomAvailable(room.RoomId, newAppointmentTime, 60);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsRoomAvailable_ReturnsTrue_WhenExcludingAppointmentId()
    {
        // Arrange
        var room = TestDataBuilder.CreateRoom();
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        
        _context.Rooms.Add(room);
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var appointmentTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
        var existingAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = appointmentTime;
            a.EndTime = appointmentTime.AddHours(1);
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(existingAppointment);
        await _context.SaveChangesAsync();

        // Act - exclude the existing appointment
        var result = await _service.IsRoomAvailable(room.RoomId, appointmentTime, 60, existingAppointment.AppointmentId);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsRoomAvailable_ReturnsTrue_WhenAppointmentsDoNotOverlap()
    {
        // Arrange
        var room = TestDataBuilder.CreateRoom();
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        
        _context.Rooms.Add(room);
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var existingAppointmentTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
        var existingAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = existingAppointmentTime;
            a.EndTime = existingAppointmentTime.AddHours(1);
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(existingAppointment);
        await _context.SaveChangesAsync();

        // Try to book non-overlapping time (after existing appointment)
        var newAppointmentTime = existingAppointmentTime.AddHours(2);

        // Act
        var result = await _service.IsRoomAvailable(room.RoomId, newAppointmentTime, 60);

        // Assert
        result.Should().BeTrue();
    }

    #endregion

    #region IsEmployeeAvailable Tests

    [Fact]
    public async Task IsEmployeeAvailable_ReturnsTrue_WhenEmployeeIsFree()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        _context.Employees.Add(employee);
        await _context.SaveChangesAsync();

        var appointmentDateTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);

        // Act
        var result = await _service.IsEmployeeAvailable(employee.EmployeeId, appointmentDateTime, 60);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsEmployeeAvailable_ReturnsFalse_WhenEmployeeHasOverlappingAppointment()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var existingAppointmentTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
        var existingAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = existingAppointmentTime;
            a.EndTime = existingAppointmentTime.AddHours(1);
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(existingAppointment);
        await _context.SaveChangesAsync();

        // Try to book overlapping time
        var newAppointmentTime = existingAppointmentTime.AddMinutes(30);

        // Act
        var result = await _service.IsEmployeeAvailable(employee.EmployeeId, newAppointmentTime, 60);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsEmployeeAvailable_ReturnsTrue_WhenOverlappingAppointmentIsCancelled()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var existingAppointmentTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
        var existingAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = existingAppointmentTime;
            a.EndTime = existingAppointmentTime.AddHours(1);
            a.AppointmentStatusId = AppointmentStatus.Cancelled_4;
        });
        _context.Appointments.Add(existingAppointment);
        await _context.SaveChangesAsync();

        // Try to book overlapping time
        var newAppointmentTime = existingAppointmentTime.AddMinutes(30);

        // Act
        var result = await _service.IsEmployeeAvailable(employee.EmployeeId, newAppointmentTime, 60);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsEmployeeAvailable_ReturnsTrue_WhenExcludingAppointmentId()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var appointmentTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
        var existingAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = appointmentTime;
            a.EndTime = appointmentTime.AddHours(1);
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(existingAppointment);
        await _context.SaveChangesAsync();

        // Act - exclude the existing appointment
        var result = await _service.IsEmployeeAvailable(employee.EmployeeId, appointmentTime, 60, existingAppointment.AppointmentId);

        // Assert
        result.Should().BeTrue();
    }

    #endregion

    #region DetectConflicts Tests

    [Fact]
    public async Task DetectConflicts_ReturnsEmptyList_WhenNoConflicts()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var appointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
            a.EndTime = DateTime.UtcNow.AddDays(1).Date.AddHours(11);
        });

        // Act
        var result = await _service.DetectConflicts(appointment);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task DetectConflicts_ReturnsEmployeeConflict_WhenEmployeeUnavailable()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var room2 = TestDataBuilder.CreateRoom(r => r.RoomId = 2);
        var patient = TestDataBuilder.CreatePatient();
        var patient2 = TestDataBuilder.CreatePatient(p => p.PatientId = 2);
        var service = TestDataBuilder.CreateService();
        
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.Rooms.Add(room2);
        _context.Patients.Add(patient);
        _context.Patients.Add(patient2);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var existingAppointmentTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
        var existingAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = existingAppointmentTime;
            a.EndTime = existingAppointmentTime.AddHours(1);
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(existingAppointment);
        await _context.SaveChangesAsync();

        var newAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room2.RoomId;
            a.PatientId = patient2.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = existingAppointmentTime.AddMinutes(30);
            a.EndTime = existingAppointmentTime.AddMinutes(90);
        });

        // Act
        var result = await _service.DetectConflicts(newAppointment);

        // Assert
        result.Should().NotBeEmpty();
        result.Should().Contain(c => c.Contains("Employee") && c.Contains("scheduling conflict"));
    }

    [Fact]
    public async Task DetectConflicts_ReturnsRoomConflict_WhenRoomUnavailable()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        var employee2 = TestDataBuilder.CreateEmployee(e => e.EmployeeId = 2);
        var room = TestDataBuilder.CreateRoom();
        var patient = TestDataBuilder.CreatePatient();
        var patient2 = TestDataBuilder.CreatePatient(p => p.PatientId = 2);
        var service = TestDataBuilder.CreateService();
        
        _context.Employees.Add(employee);
        _context.Employees.Add(employee2);
        _context.Rooms.Add(room);
        _context.Patients.Add(patient);
        _context.Patients.Add(patient2);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var existingAppointmentTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
        var existingAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = existingAppointmentTime;
            a.EndTime = existingAppointmentTime.AddHours(1);
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(existingAppointment);
        await _context.SaveChangesAsync();

        var newAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient2.PatientId;
            a.EmployeeId = employee2.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = existingAppointmentTime.AddMinutes(30);
            a.EndTime = existingAppointmentTime.AddMinutes(90);
        });

        // Act
        var result = await _service.DetectConflicts(newAppointment);

        // Assert
        result.Should().NotBeEmpty();
        result.Should().Contain(c => c.Contains("Room") && c.Contains("not available"));
    }

    [Fact]
    public async Task DetectConflicts_ReturnsBothConflicts_WhenEmployeeAndRoomUnavailable()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var patient = TestDataBuilder.CreatePatient();
        var patient2 = TestDataBuilder.CreatePatient(p => p.PatientId = 2);
        var service = TestDataBuilder.CreateService();
        
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.Patients.Add(patient);
        _context.Patients.Add(patient2);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var existingAppointmentTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
        var existingAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = existingAppointmentTime;
            a.EndTime = existingAppointmentTime.AddHours(1);
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(existingAppointment);
        await _context.SaveChangesAsync();

        var newAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient2.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = existingAppointmentTime.AddMinutes(30);
            a.EndTime = existingAppointmentTime.AddMinutes(90);
        });

        // Act
        var result = await _service.DetectConflicts(newAppointment);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(c => c.Contains("Employee"));
        result.Should().Contain(c => c.Contains("Room"));
    }

    [Fact]
    public async Task DetectConflicts_DoesNotCheckRoom_WhenRoomIdIsZero()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var existingAppointmentTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
        var existingAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = existingAppointmentTime;
            a.EndTime = existingAppointmentTime.AddHours(1);
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(existingAppointment);
        await _context.SaveChangesAsync();

        var newAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = 0; // Room not specified
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = existingAppointmentTime.AddMinutes(30);
            a.EndTime = existingAppointmentTime.AddMinutes(90);
        });

        // Act
        var result = await _service.DetectConflicts(newAppointment);

        // Assert
        result.Should().Contain(c => c.Contains("Employee"));
        result.Should().NotContain(c => c.Contains("Room"));
    }

    [Fact]
    public async Task DetectConflicts_UsesServiceDuration_WhenServiceExists()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService(s => s.Duration = 90);
        
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var appointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
            a.EndTime = DateTime.UtcNow.AddDays(1).Date.AddHours(11).AddMinutes(30);
        });

        // Act
        var result = await _service.DetectConflicts(appointment);

        // Assert - should use 90 minutes duration from service
        result.Should().BeEmpty();
    }

    #endregion

    #region CreateRecurringAppointments Tests

    [Fact]
    public async Task CreateRecurringAppointments_CreatesDailyRecurringAppointments()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var baseAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
            a.EndTime = DateTime.UtcNow.AddDays(1).Date.AddHours(11);
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(baseAppointment);
        await _context.SaveChangesAsync();

        var recurrence = new AppointmentRecurrence
        {
            RecurrencePattern = "daily",
            Interval = 1,
            EndDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(4)),
            Occurrences = null,
            IsActive = true
        };

        // Act
        var result = await _service.CreateRecurringAppointments(baseAppointment, recurrence, 1);

        // Assert
        result.Should().HaveCountGreaterThan(0);
        var createdAppointments = await _context.Appointments
            .Where(a => a.RecurrenceParentId == baseAppointment.AppointmentId)
            .ToListAsync();
        createdAppointments.Should().HaveCount(result.Count);
    }

    [Fact]
    public async Task CreateRecurringAppointments_CreatesWeeklyRecurringAppointments()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var baseAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
            a.EndTime = DateTime.UtcNow.AddDays(1).Date.AddHours(11);
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(baseAppointment);
        await _context.SaveChangesAsync();

        var recurrence = new AppointmentRecurrence
        {
            RecurrencePattern = "weekly",
            Interval = 1,
            EndDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(21)),
            Occurrences = null,
            IsActive = true
        };

        // Act
        var result = await _service.CreateRecurringAppointments(baseAppointment, recurrence, 1);

        // Assert
        result.Should().HaveCountGreaterThan(0);
        var createdAppointments = await _context.Appointments
            .Where(a => a.RecurrenceParentId == baseAppointment.AppointmentId)
            .ToListAsync();
        createdAppointments.Should().HaveCount(result.Count);
    }

    [Fact]
    public async Task CreateRecurringAppointments_CreatesMonthlyRecurringAppointments()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var baseAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
            a.EndTime = DateTime.UtcNow.AddDays(1).Date.AddHours(11);
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(baseAppointment);
        await _context.SaveChangesAsync();

        var recurrence = new AppointmentRecurrence
        {
            RecurrencePattern = "monthly",
            Interval = 1,
            EndDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(3)),
            Occurrences = null,
            IsActive = true
        };

        // Act
        var result = await _service.CreateRecurringAppointments(baseAppointment, recurrence, 1);

        // Assert
        result.Should().HaveCountGreaterThan(0);
    }

    [Fact]
    public async Task CreateRecurringAppointments_RespectsOccurrencesLimit()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var baseAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
            a.EndTime = DateTime.UtcNow.AddDays(1).Date.AddHours(11);
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(baseAppointment);
        await _context.SaveChangesAsync();

        var recurrence = new AppointmentRecurrence
        {
            RecurrencePattern = "daily",
            Interval = 1,
            EndDate = null,
            Occurrences = 3,
            IsActive = true
        };

        // Act
        var result = await _service.CreateRecurringAppointments(baseAppointment, recurrence, 1);

        // Assert
        result.Should().HaveCount(3);
    }

    [Fact]
    public async Task CreateRecurringAppointments_SkipsConflictingOccurrences()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var patient = TestDataBuilder.CreatePatient();
        var patient2 = TestDataBuilder.CreatePatient(p => p.PatientId = 2);
        var service = TestDataBuilder.CreateService();
        
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.Patients.Add(patient);
        _context.Patients.Add(patient2);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var baseAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
            a.EndTime = DateTime.UtcNow.AddDays(1).Date.AddHours(11);
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(baseAppointment);
        await _context.SaveChangesAsync();

        // Create a conflicting appointment on day 2
        var conflictingTime = DateTime.UtcNow.AddDays(2).Date.AddHours(10);
        var conflictingAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient2.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = conflictingTime;
            a.EndTime = conflictingTime.AddHours(1);
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(conflictingAppointment);
        await _context.SaveChangesAsync();

        var recurrence = new AppointmentRecurrence
        {
            RecurrencePattern = "daily",
            Interval = 1,
            EndDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(4)),
            Occurrences = null,
            IsActive = true
        };

        // Act
        var result = await _service.CreateRecurringAppointments(baseAppointment, recurrence, 1);

        // Assert - should skip the conflicting day
        result.Should().HaveCountGreaterThan(0);
        var createdAppointments = await _context.Appointments
            .Where(a => a.RecurrenceParentId == baseAppointment.AppointmentId)
            .ToListAsync();
        createdAppointments.Should().NotContain(a => a.StartTime.Date == conflictingTime.Date);
    }

    #endregion

    #region AddToWaitlist Tests

    [Fact]
    public async Task AddToWaitlist_CreatesWaitlistEntry()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var waitlist = TestDataBuilder.CreateWaitlist(w => 
        {
            w.PatientId = patient.PatientId;
            w.ServiceId = service.ServiceId;
            w.Status = "Active";
            w.ExpiresAt = DateTime.UtcNow.AddDays(30);
        });

        // Act
        var result = await _service.AddToWaitlist(waitlist);

        // Assert
        result.Should().NotBeNull();
        result.WaitlistId.Should().BeGreaterThan(0);
        var savedWaitlist = await _context.Waitlists.FindAsync(result.WaitlistId);
        savedWaitlist.Should().NotBeNull();
    }

    [Fact]
    public async Task AddToWaitlist_SetsDefaultExpiration_WhenNotProvided()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var waitlist = TestDataBuilder.CreateWaitlist(w => 
        {
            w.PatientId = patient.PatientId;
            w.ServiceId = service.ServiceId;
            w.Status = "Active";
            w.ExpiresAt = null;
        });

        // Act
        var result = await _service.AddToWaitlist(waitlist);

        // Assert
        result.ExpiresAt.Should().NotBeNull();
        result.ExpiresAt.Should().BeCloseTo(DateTime.UtcNow.AddDays(30), TimeSpan.FromMinutes(5));
    }

    [Fact]
    public async Task AddToWaitlist_PreservesExpiration_WhenProvided()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var expirationDate = DateTime.UtcNow.AddDays(15);
        var waitlist = TestDataBuilder.CreateWaitlist(w => 
        {
            w.PatientId = patient.PatientId;
            w.ServiceId = service.ServiceId;
            w.Status = "Active";
            w.ExpiresAt = expirationDate;
        });

        // Act
        var result = await _service.AddToWaitlist(waitlist);

        // Assert
        result.ExpiresAt.Should().BeCloseTo(expirationDate, TimeSpan.FromMinutes(1));
    }

    #endregion

    #region ProcessWaitlist Tests

    [Fact]
    public async Task ProcessWaitlist_CreatesAppointments_WhenSlotsAvailable()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var service = TestDataBuilder.CreateService(s => s.DepartmentId = 1);
        var department = TestDataBuilder.CreateDepartment();
        
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        employee.DepartmentId = 1;
        _context.Rooms.Add(room);
        _context.Services.Add(service);
        _context.Departments.Add(department);
        await _context.SaveChangesAsync();

        var waitlist = TestDataBuilder.CreateWaitlist(w => 
        {
            w.PatientId = patient.PatientId;
            w.ServiceId = service.ServiceId;
            w.Status = "Active";
            w.ExpiresAt = DateTime.UtcNow.AddDays(30);
            w.Priority = 1;
            w.AddedAt = DateTime.UtcNow;
        });
        _context.Waitlists.Add(waitlist);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ProcessWaitlist(10);

        // Assert
        result.Should().HaveCountGreaterThan(0);
        var createdAppointment = await _context.Appointments
            .FirstOrDefaultAsync(a => a.WaitlistId == waitlist.WaitlistId);
        createdAppointment.Should().NotBeNull();
        
        var updatedWaitlist = await _context.Waitlists.FindAsync(waitlist.WaitlistId);
        updatedWaitlist!.Status.Should().Be("Booked");
        updatedWaitlist.BookedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task ProcessWaitlist_RespectsMaxSlotsLimit()
    {
        // Arrange
        var service = TestDataBuilder.CreateService(s => s.DepartmentId = 1);
        var department = TestDataBuilder.CreateDepartment();
        var employee = TestDataBuilder.CreateEmployee(e => e.DepartmentId = 1);
        var room = TestDataBuilder.CreateRoom();
        
        _context.Services.Add(service);
        _context.Departments.Add(department);
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();

        // Create multiple waitlist entries
        for (int i = 1; i <= 5; i++)
        {
            var patient = TestDataBuilder.CreatePatient(p => p.PatientId = i);
            _context.Patients.Add(patient);
            
            var waitlist = TestDataBuilder.CreateWaitlist(w => 
            {
                w.WaitlistId = i;
                w.PatientId = patient.PatientId;
                w.ServiceId = service.ServiceId;
                w.Status = "Active";
                w.ExpiresAt = DateTime.UtcNow.AddDays(30);
                w.Priority = 1;
                w.AddedAt = DateTime.UtcNow;
            });
            _context.Waitlists.Add(waitlist);
        }
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ProcessWaitlist(3);

        // Assert
        result.Should().HaveCountLessOrEqualTo(3);
    }

    [Fact]
    public async Task ProcessWaitlist_OnlyProcessesActiveWaitlistEntries()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService(s => s.DepartmentId = 1);
        var department = TestDataBuilder.CreateDepartment();
        var employee = TestDataBuilder.CreateEmployee(e => e.DepartmentId = 1);
        var room = TestDataBuilder.CreateRoom();
        
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.Departments.Add(department);
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();

        var activeWaitlist = TestDataBuilder.CreateWaitlist(w => 
        {
            w.PatientId = patient.PatientId;
            w.ServiceId = service.ServiceId;
            w.Status = "Active";
            w.ExpiresAt = DateTime.UtcNow.AddDays(30);
        });
        
        var expiredWaitlist = TestDataBuilder.CreateWaitlist(w => 
        {
            w.WaitlistId = 2;
            w.PatientId = patient.PatientId;
            w.ServiceId = service.ServiceId;
            w.Status = "Active";
            w.ExpiresAt = DateTime.UtcNow.AddDays(-1); // Expired
        });
        
        var bookedWaitlist = TestDataBuilder.CreateWaitlist(w => 
        {
            w.WaitlistId = 3;
            w.PatientId = patient.PatientId;
            w.ServiceId = service.ServiceId;
            w.Status = "Booked";
            w.ExpiresAt = DateTime.UtcNow.AddDays(30);
        });

        _context.Waitlists.Add(activeWaitlist);
        _context.Waitlists.Add(expiredWaitlist);
        _context.Waitlists.Add(bookedWaitlist);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ProcessWaitlist(10);

        // Assert
        var createdAppointments = await _context.Appointments
            .Where(a => a.WaitlistId == activeWaitlist.WaitlistId)
            .ToListAsync();
        createdAppointments.Should().HaveCountGreaterThan(0);
        
        var expiredAppointments = await _context.Appointments
            .Where(a => a.WaitlistId == expiredWaitlist.WaitlistId)
            .ToListAsync();
        expiredAppointments.Should().BeEmpty();
        
        var bookedAppointments = await _context.Appointments
            .Where(a => a.WaitlistId == bookedWaitlist.WaitlistId)
            .ToListAsync();
        bookedAppointments.Should().BeEmpty();
    }

    [Fact]
    public async Task ProcessWaitlist_OrdersByPriorityThenDate()
    {
        // Arrange
        var service = TestDataBuilder.CreateService(s => s.DepartmentId = 1);
        var department = TestDataBuilder.CreateDepartment();
        var employee = TestDataBuilder.CreateEmployee(e => e.DepartmentId = 1);
        var room = TestDataBuilder.CreateRoom();
        
        _context.Services.Add(service);
        _context.Departments.Add(department);
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();

        var patient1 = TestDataBuilder.CreatePatient(p => p.PatientId = 1);
        var patient2 = TestDataBuilder.CreatePatient(p => p.PatientId = 2);
        _context.Patients.Add(patient1);
        _context.Patients.Add(patient2);
        await _context.SaveChangesAsync();

        // High priority, added later
        var highPriorityWaitlist = TestDataBuilder.CreateWaitlist(w => 
        {
            w.WaitlistId = 1;
            w.PatientId = patient1.PatientId;
            w.ServiceId = service.ServiceId;
            w.Status = "Active";
            w.ExpiresAt = DateTime.UtcNow.AddDays(30);
            w.Priority = 10;
            w.AddedAt = DateTime.UtcNow.AddHours(1);
        });
        
        // Low priority, added earlier
        var lowPriorityWaitlist = TestDataBuilder.CreateWaitlist(w => 
        {
            w.WaitlistId = 2;
            w.PatientId = patient2.PatientId;
            w.ServiceId = service.ServiceId;
            w.Status = "Active";
            w.ExpiresAt = DateTime.UtcNow.AddDays(30);
            w.Priority = 1;
            w.AddedAt = DateTime.UtcNow;
        });

        _context.Waitlists.Add(highPriorityWaitlist);
        _context.Waitlists.Add(lowPriorityWaitlist);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ProcessWaitlist(1);

        // Assert - High priority should be processed first
        result.Should().HaveCount(1);
        var createdAppointment = await _context.Appointments
            .FirstOrDefaultAsync(a => a.WaitlistId == highPriorityWaitlist.WaitlistId);
        createdAppointment.Should().NotBeNull();
    }

    #endregion

    #region MarkAsNoShow Tests

    [Fact]
    public async Task MarkAsNoShow_UpdatesAppointmentStatus()
    {
        // Arrange
        var appointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var noShowReasonId = 1;

        // Act
        await _service.MarkAsNoShow((int)appointment.AppointmentId, noShowReasonId, 1);

        // Assert
        var updatedAppointment = await _context.Appointments.FindAsync(appointment.AppointmentId);
        updatedAppointment!.AppointmentStatusId.Should().Be(AppointmentStatus.NoShow_5);
        updatedAppointment.NoShowReasonId.Should().Be(noShowReasonId);
        updatedAppointment.UpdatedAt.Should().NotBeNull();
        updatedAppointment.UpdatedBy.Should().Be(1);
    }

    [Fact]
    public async Task MarkAsNoShow_ThrowsException_WhenAppointmentNotFound()
    {
        // Arrange
        var nonExistentAppointmentId = 99999;
        var noShowReasonId = 1;

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => 
            _service.MarkAsNoShow(nonExistentAppointmentId, noShowReasonId, 1));
    }

    #endregion

    #region RescheduleAppointment Tests

    [Fact]
    public async Task RescheduleAppointment_UpdatesAppointment_WhenNoConflicts()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var originalDateTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
        var appointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = originalDateTime;
            a.EndTime = originalDateTime.AddHours(1);
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var newDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2));
        var newTime = new TimeOnly(14, 0);

        // Act
        var result = await _service.RescheduleAppointment((int)appointment.AppointmentId, newDate, newTime, 1);

        // Assert
        result.Should().BeTrue();
        var updatedAppointment = await _context.Appointments.FindAsync(appointment.AppointmentId);
        updatedAppointment!.StartTime.Date.Should().Be(newDate.ToDateTime(newTime).Date);
        updatedAppointment.StartTime.TimeOfDay.Should().Be(newTime.ToTimeSpan());
        updatedAppointment.UpdatedAt.Should().NotBeNull();
        updatedAppointment.UpdatedBy.Should().Be(1);
    }

    [Fact]
    public async Task RescheduleAppointment_ReturnsFalse_WhenConflictsExist()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var patient = TestDataBuilder.CreatePatient();
        var patient2 = TestDataBuilder.CreatePatient(p => p.PatientId = 2);
        var service = TestDataBuilder.CreateService();
        
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.Patients.Add(patient);
        _context.Patients.Add(patient2);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var originalDateTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
        var appointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = originalDateTime;
            a.EndTime = originalDateTime.AddHours(1);
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Create conflicting appointment
        var conflictingDateTime = DateTime.UtcNow.AddDays(2).Date.AddHours(14);
        var conflictingAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient2.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = conflictingDateTime;
            a.EndTime = conflictingDateTime.AddHours(1);
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(conflictingAppointment);
        await _context.SaveChangesAsync();

        var newDate = DateOnly.FromDateTime(conflictingDateTime);
        var newTime = new TimeOnly(14, 0);

        // Act
        var result = await _service.RescheduleAppointment((int)appointment.AppointmentId, newDate, newTime, 1);

        // Assert
        result.Should().BeFalse();
        var unchangedAppointment = await _context.Appointments.FindAsync(appointment.AppointmentId);
        unchangedAppointment!.StartTime.Should().Be(originalDateTime);
    }

    [Fact]
    public async Task RescheduleAppointment_ThrowsException_WhenAppointmentNotFound()
    {
        // Arrange
        var nonExistentAppointmentId = 99999;
        var newDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2));
        var newTime = new TimeOnly(14, 0);

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => 
            _service.RescheduleAppointment(nonExistentAppointmentId, newDate, newTime, 1));
    }

    #endregion

    #region GetAvailableTimeSlots Tests

    [Fact]
    public async Task GetAvailableTimeSlots_ReturnsAvailableSlots_WhenEmployeeIsFree()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        _context.Employees.Add(employee);
        await _context.SaveChangesAsync();

        var dateTime = DateTime.UtcNow.AddDays(1).Date;

        // Act
        var result = await _service.GetAvailableTimeSlots(employee.EmployeeId, dateTime, 60);

        // Assert
        result.Should().NotBeEmpty();
        result.Should().HaveCountGreaterThan(0);
    }

    [Fact]
    public async Task GetAvailableTimeSlots_ExcludesBookedSlots()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var dateTime = DateTime.UtcNow.AddDays(1).Date;
        var bookedTime = dateTime.AddHours(10);
        
        var bookedAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = bookedTime;
            a.EndTime = bookedTime.AddHours(1);
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(bookedAppointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAvailableTimeSlots(employee.EmployeeId, dateTime, 60);

        // Assert
        result.Should().NotContain(new TimeOnly(10, 0));
    }

    #endregion

    #region GetAvailableRooms Tests

    [Fact]
    public async Task GetAvailableRooms_ReturnsAvailableRooms_WhenRoomsAreFree()
    {
        // Arrange
        var room1 = TestDataBuilder.CreateRoom();
        var room2 = TestDataBuilder.CreateRoom(r => r.RoomId = 2);
        room2.IsActive = true;
        _context.Rooms.Add(room1);
        _context.Rooms.Add(room2);
        await _context.SaveChangesAsync();

        var appointmentDateTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);

        // Act
        var result = await _service.GetAvailableRooms(appointmentDateTime, 60);

        // Assert
        result.Should().NotBeEmpty();
        result.Should().Contain(room1.RoomId);
        result.Should().Contain(room2.RoomId);
    }

    [Fact]
    public async Task GetAvailableRooms_ExcludesBookedRooms()
    {
        // Arrange
        var room1 = TestDataBuilder.CreateRoom();
        var room2 = TestDataBuilder.CreateRoom(r => r.RoomId = 2);
        var employee = TestDataBuilder.CreateEmployee();
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        
        _context.Rooms.Add(room1);
        _context.Rooms.Add(room2);
        _context.Employees.Add(employee);
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var appointmentDateTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);
        
        var bookedAppointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.RoomId = room1.RoomId;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = appointmentDateTime;
            a.EndTime = appointmentDateTime.AddHours(1);
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(bookedAppointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAvailableRooms(appointmentDateTime, 60);

        // Assert
        result.Should().NotContain(room1.RoomId);
        result.Should().Contain(room2.RoomId);
    }

    [Fact]
    public async Task GetAvailableRooms_OnlyReturnsActiveRooms()
    {
        // Arrange
        var activeRoom = TestDataBuilder.CreateRoom();
        var inactiveRoom = TestDataBuilder.CreateRoom(r => 
        {
            r.RoomId = 2;
            r.IsActive = false;
        });
        
        _context.Rooms.Add(activeRoom);
        _context.Rooms.Add(inactiveRoom);
        await _context.SaveChangesAsync();

        var appointmentDateTime = DateTime.UtcNow.AddDays(1).Date.AddHours(10);

        // Act
        var result = await _service.GetAvailableRooms(appointmentDateTime, 60);

        // Assert
        result.Should().Contain(activeRoom.RoomId);
        result.Should().NotContain(inactiveRoom.RoomId);
    }

    #endregion
}

