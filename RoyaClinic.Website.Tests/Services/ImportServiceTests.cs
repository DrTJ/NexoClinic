using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using System.Text;
using Xunit;

namespace RoyaClinic.Website.Tests.Services;

public class ImportServiceTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly ImportService _service;

    public ImportServiceTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _service = new ImportService(_context);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region ImportPatientsFromCsv Tests

    [Fact]
    public async Task ImportPatientsFromCsv_ImportsValidPatients()
    {
        // Arrange
        var csvContent = "FirstName,LastName,PhoneNumber,Email\nJohn,Doe,09123456789,john@test.com";
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

        // Act
        var result = await _service.ImportPatientsFromCsv(stream, validateOnly: false);

        // Assert
        result.SuccessfulImports.Should().Be(1);
        result.ValidRecords.Should().Be(1);
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public async Task ImportPatientsFromCsv_ValidatesOnly_WhenValidateOnlyIsTrue()
    {
        // Arrange
        var csvContent = "FirstName,LastName,PhoneNumber,Email\nJohn,Doe,09123456789,john@test.com";
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

        // Act
        var result = await _service.ImportPatientsFromCsv(stream, validateOnly: true);

        // Assert
        result.SuccessfulImports.Should().Be(0);
        result.ValidRecords.Should().Be(1);
        var patientCount = await _context.Patients.CountAsync();
        patientCount.Should().Be(0); // No patients should be imported
    }

    [Fact]
    public async Task ImportPatientsFromCsv_ReportsErrors_WhenRequiredFieldsMissing()
    {
        // Arrange
        var csvContent = "FirstName,LastName,PhoneNumber,Email\nJohn,,09123456789,john@test.com";
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

        // Act
        var result = await _service.ImportPatientsFromCsv(stream, validateOnly: false);

        // Assert
        result.Errors.Should().NotBeEmpty();
        result.InvalidRecords.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task ImportPatientsFromCsv_ReportsError_WhenDuplicatePhoneNumber()
    {
        // Arrange
        var existingPatient = TestDataBuilder.CreatePatient(p => p.Phone = "09123456789");
        _context.Patients.Add(existingPatient);
        await _context.SaveChangesAsync();

        var csvContent = "FirstName,LastName,PhoneNumber,Email\nJohn,Doe,09123456789,john@test.com";
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

        // Act
        var result = await _service.ImportPatientsFromCsv(stream, validateOnly: false);

        // Assert
        result.Errors.Should().NotBeEmpty();
        result.Errors.Any(e => e.Message.Contains("already exists")).Should().BeTrue();
    }

    #endregion

    #region ImportAppointmentsFromCsv Tests

    [Fact]
    public async Task ImportAppointmentsFromCsv_ImportsValidAppointments()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => p.Phone = "09123456789");
        var service = TestDataBuilder.CreateService(s => s.Name = "Test Service");
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var csvContent = "PatientPhone,ServiceName,StartTime\n09123456789,Test Service," + DateTime.UtcNow.AddDays(1).ToString("yyyy-MM-dd HH:mm");
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

        // Act
        var result = await _service.ImportAppointmentsFromCsv(stream, validateOnly: false);

        // Assert
        result.SuccessfulImports.Should().Be(1);
        result.ValidRecords.Should().Be(1);
    }

    [Fact]
    public async Task ImportAppointmentsFromCsv_ReportsError_WhenPatientNotFound()
    {
        // Arrange
        var csvContent = "PatientPhone,ServiceName,StartTime\n09999999999,Test Service," + DateTime.UtcNow.AddDays(1).ToString("yyyy-MM-dd HH:mm");
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

        // Act
        var result = await _service.ImportAppointmentsFromCsv(stream, validateOnly: false);

        // Assert
        result.Errors.Should().NotBeEmpty();
        result.Errors.Any(e => e.Message.Contains("not found")).Should().BeTrue();
    }

    [Fact]
    public async Task ImportAppointmentsFromCsv_ReportsError_WhenServiceNotFound()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => p.Phone = "09123456789");
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var csvContent = "PatientPhone,ServiceName,StartTime\n09123456789,Nonexistent Service," + DateTime.UtcNow.AddDays(1).ToString("yyyy-MM-dd HH:mm");
        var stream = new MemoryStream(Encoding.UTF8.GetBytes(csvContent));

        // Act
        var result = await _service.ImportAppointmentsFromCsv(stream, validateOnly: false);

        // Assert
        result.Errors.Should().NotBeEmpty();
        result.Errors.Any(e => e.Message.Contains("Service not found")).Should().BeTrue();
    }

    #endregion
}

