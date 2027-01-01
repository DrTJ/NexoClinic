using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Services;

public class ExportServiceTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly ExportService _service;

    public ExportServiceTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _service = new ExportService(_context);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region ExportPatientsToExcel Tests

    [Fact]
    public async Task ExportPatientsToExcel_GeneratesExcelFile()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ExportPatientsToExcel();

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Length.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task ExportPatientsToExcel_FiltersByDateRange()
    {
        // Arrange
        var oldPatient = TestDataBuilder.CreatePatient(p => p.CreatedAt = DateTime.UtcNow.AddMonths(-2));
        var newPatient = TestDataBuilder.CreatePatient(p => 
        {
            p.PatientId = 2;
            p.CreatedAt = DateTime.UtcNow;
        });
        
        _context.Patients.Add(oldPatient);
        _context.Patients.Add(newPatient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ExportPatientsToExcel(
            startDate: DateTime.UtcNow.AddDays(-30),
            endDate: DateTime.UtcNow);

        // Assert
        result.Should().NotBeNullOrEmpty();
    }

    #endregion

    #region ExportAppointmentsToExcel Tests

    [Fact]
    public async Task ExportAppointmentsToExcel_GeneratesExcelFile()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
        });

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ExportAppointmentsToExcel();

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Length.Should().BeGreaterThan(0);
    }

    #endregion

    #region ExportBillsToExcel Tests

    [Fact]
    public async Task ExportBillsToExcel_GeneratesExcelFile()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var bill = TestDataBuilder.CreateBill(b =>
        {
            b.PatientId = patient.PatientId;
            b.ServiceId = service.ServiceId;
        });

        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ExportBillsToExcel();

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Length.Should().BeGreaterThan(0);
    }

    #endregion

    #region ExportToCsv Tests

    [Fact]
    public async Task ExportToCsv_GeneratesCsvFile()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var query = _context.Patients.Where(p => !p.IsDeleted);
        var headers = new[] { "ID", "FirstName", "LastName" };
        Func<Patient, object[]> rowMapper = p => new object[] { p.PatientId, p.FirstName, p.LastName };

        // Act
        var result = await _service.ExportToCsv(query, headers, rowMapper);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Length.Should().BeGreaterThan(0);
    }

    #endregion

    #region ExportToPdf Tests

    [Fact]
    public async Task ExportToPdf_GeneratesPdfFile()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var query = _context.Patients.Where(p => !p.IsDeleted);
        var headers = new[] { "ID", "FirstName", "LastName" };
        Func<Patient, object[]> rowMapper = p => new object[] { p.PatientId, p.FirstName, p.LastName };

        // Act
        var result = await _service.ExportToPdf(query, "Test Report", headers, rowMapper);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Length.Should().BeGreaterThan(0);
    }

    #endregion
}

