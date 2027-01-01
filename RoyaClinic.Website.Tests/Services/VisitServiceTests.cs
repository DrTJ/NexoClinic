using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Services;

public class VisitServiceTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly VisitService _service;

    public VisitServiceTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _service = new VisitService(_context);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region CreateVisitFromAppointment Tests

    [Fact]
    public async Task CreateVisitFromAppointment_CreatesVisit_WhenAppointmentIsCompleted()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        var completedStatus = _context.AppointmentStatuses.First(s => s.AppointmentStatusTitle_En == "Completed");
        
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.AppointmentStatusId = completedStatus.AppointmentStatusId;
        });

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.CreateVisitFromAppointment(appointment.AppointmentId, 1);

        // Assert
        result.Should().NotBeNull();
        result.PatientId.Should().Be(patient.PatientId);
        result.MainPractitionerId.Should().Be(employee.EmployeeId);
        result.AppointmentId.Should().Be(appointment.AppointmentId);
    }

    [Fact]
    public async Task CreateVisitFromAppointment_ThrowsException_WhenAppointmentNotFound()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => 
            _service.CreateVisitFromAppointment(99999, 1));
    }

    [Fact]
    public async Task CreateVisitFromAppointment_ThrowsException_WhenAppointmentNotCompleted()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        var scheduledStatus = _context.AppointmentStatuses.First(s => s.AppointmentStatusTitle_En == "Scheduled");
        
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.AppointmentStatusId = scheduledStatus.AppointmentStatusId;
        });

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => 
            _service.CreateVisitFromAppointment(appointment.AppointmentId, 1));
    }

    [Fact]
    public async Task CreateVisitFromAppointment_ThrowsException_WhenVisitAlreadyExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        var completedStatus = _context.AppointmentStatuses.First(s => s.AppointmentStatusTitle_En == "Completed");
        
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.AppointmentStatusId = completedStatus.AppointmentStatusId;
        });

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var visit = TestDataBuilder.CreateVisit(v =>
        {
            v.PatientId = patient.PatientId;
            v.MainPractitionerId = employee.EmployeeId;
            v.AppointmentId = appointment.AppointmentId;
        });

        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() => 
            _service.CreateVisitFromAppointment(appointment.AppointmentId, 1));
    }

    #endregion

    #region AddServicesToVisit Tests

    [Fact]
    public async Task AddServicesToVisit_AddsServices()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service1 = TestDataBuilder.CreateService();
        var service2 = TestDataBuilder.CreateService(s => s.ServiceId = 2);
        
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service1);
        _context.Services.Add(service2);
        await _context.SaveChangesAsync();

        var visit = TestDataBuilder.CreateVisit(v =>
        {
            v.PatientId = patient.PatientId;
            v.MainPractitionerId = employee.EmployeeId;
        });

        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        // Act
        await _service.AddServicesToVisit(visit.VisitId, new List<long> { service1.ServiceId, service2.ServiceId }, 1);

        // Assert
        var visitServices = await _context.PatientVisitServices
            .Where(pvs => pvs.VisitId == visit.VisitId)
            .ToListAsync();
        visitServices.Should().HaveCount(2);
    }

    [Fact]
    public async Task AddServicesToVisit_ThrowsException_WhenVisitNotFound()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => 
            _service.AddServicesToVisit(99999, new List<long> { 1 }, 1));
    }

    #endregion

    #region CalculateVisitDuration Tests

    [Fact]
    public async Task CalculateVisitDuration_ReturnsServiceDuration_WhenAppointmentExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService(s => s.Duration = 90);
        var completedStatus = _context.AppointmentStatuses.First(s => s.AppointmentStatusTitle_En == "Completed");
        
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.AppointmentStatusId = completedStatus.AppointmentStatusId;
        });

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var visit = TestDataBuilder.CreateVisit(v =>
        {
            v.PatientId = patient.PatientId;
            v.MainPractitionerId = employee.EmployeeId;
            v.AppointmentId = appointment.AppointmentId;
        });

        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.CalculateVisitDuration(visit.VisitId);

        // Assert
        result.Should().Be(90);
    }

    #endregion

    #region GenerateVisitSummary Tests

    [Fact]
    public async Task GenerateVisitSummary_GeneratesSummary()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService(s => s.Name = "Test Service");
        
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var visit = TestDataBuilder.CreateVisit(v =>
        {
            v.PatientId = patient.PatientId;
            v.MainPractitionerId = employee.EmployeeId;
        });

        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        var patientVisitService = new PatientVisitService
        {
            VisitId = visit.VisitId,
            ServiceId = service.ServiceId,
            EmployeeId = employee.EmployeeId,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };

        _context.PatientVisitServices.Add(patientVisitService);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GenerateVisitSummary(visit.VisitId);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().Contain("Test Service");
    }

    #endregion

    #region GetPatientVisitStatistics Tests

    [Fact]
    public async Task GetPatientVisitStatistics_CalculatesStatistics()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var visit = TestDataBuilder.CreateVisit(v =>
        {
            v.PatientId = patient.PatientId;
            v.MainPractitionerId = employee.EmployeeId;
        });

        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetPatientVisitStatistics(patient.PatientId);

        // Assert
        result.Should().NotBeNull();
        result.TotalVisits.Should().BeGreaterThan(0);
    }

    #endregion
}

