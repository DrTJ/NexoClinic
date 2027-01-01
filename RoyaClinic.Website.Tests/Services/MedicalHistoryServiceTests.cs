using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Services;

public class MedicalHistoryServiceTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly MedicalHistoryService _service;

    public MedicalHistoryServiceTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _service = new MedicalHistoryService(_context);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region GetPatientTimeline Tests

    [Fact]
    public async Task GetPatientTimeline_ReturnsTimelineEvents()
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
            a.StartTime = DateTime.UtcNow;
            a.AppointmentStatusId = completedStatus.AppointmentStatusId;
        });

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetPatientTimeline((int)patient.PatientId);

        // Assert
        result.Should().NotBeEmpty();
        result.Any(e => e.EventType == "Appointment").Should().BeTrue();
    }

    [Fact]
    public async Task GetPatientTimeline_IncludesMedications()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var medication = TestDataBuilder.CreatePatientMedication(m =>
        {
            m.PatientId = patient.PatientId;
            m.IsActive = true;
        });

        _context.PatientMedications.Add(medication);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetPatientTimeline((int)patient.PatientId);

        // Assert
        result.Should().NotBeEmpty();
        result.Any(e => e.EventType == "Medication").Should().BeTrue();
    }

    [Fact]
    public async Task GetPatientTimeline_IncludesAllergies()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var allergy = TestDataBuilder.CreatePatientAllergy(a =>
        {
            a.PatientId = patient.PatientId;
            a.IsActive = true;
        });

        _context.PatientAllergies.Add(allergy);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetPatientTimeline((int)patient.PatientId);

        // Assert
        result.Should().NotBeEmpty();
        result.Any(e => e.EventType == "Allergy").Should().BeTrue();
    }

    #endregion

    #region GetVisitFrequencyStats Tests

    [Fact]
    public async Task GetVisitFrequencyStats_CalculatesStats_WhenAppointmentsExist()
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

        var appointment1 = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = DateTime.UtcNow.AddDays(-30);
            a.AppointmentStatusId = completedStatus.AppointmentStatusId;
        });

        var appointment2 = TestDataBuilder.CreateAppointment(a =>
        {
            a.AppointmentId = 2;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.StartTime = DateTime.UtcNow;
            a.AppointmentStatusId = completedStatus.AppointmentStatusId;
        });

        _context.Appointments.Add(appointment1);
        _context.Appointments.Add(appointment2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetVisitFrequencyStats((int)patient.PatientId);

        // Assert
        result.Should().NotBeNull();
        result.TotalVisits.Should().Be(2);
    }

    [Fact]
    public async Task GetVisitFrequencyStats_ReturnsZero_WhenNoAppointments()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetVisitFrequencyStats((int)patient.PatientId);

        // Assert
        result.Should().NotBeNull();
        result.TotalVisits.Should().Be(0);
    }

    #endregion

    #region GetTreatmentProgress Tests

    [Fact]
    public async Task GetTreatmentProgress_CalculatesProgress()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        await _context.SaveChangesAsync();

        var visit = TestDataBuilder.CreateVisit(v =>
        {
            v.PatientId = patient.PatientId;
            v.MainPractitionerId = employee.EmployeeId;
        });

        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetTreatmentProgress((int)patient.PatientId);

        // Assert
        result.Should().NotBeNull();
        result.TotalVisits.Should().BeGreaterThan(0);
    }

    #endregion

    #region GetMedicalHistorySummary Tests

    [Fact]
    public async Task GetMedicalHistorySummary_ReturnsSummary()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetMedicalHistorySummary((int)patient.PatientId);

        // Assert
        result.Should().NotBeNull();
        result.PatientId.Should().Be((int)patient.PatientId);
    }

    [Fact]
    public async Task GetMedicalHistorySummary_ThrowsException_WhenPatientNotFound()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => 
            _service.GetMedicalHistorySummary(99999));
    }

    #endregion
}

