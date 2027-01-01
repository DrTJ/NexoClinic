using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class PatientDocumentControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<FileStorageService> _mockFileStorageService;
    private readonly Mock<PermissionService> _mockPermissionService;
    private readonly PatientDocumentController _controller;

    public PatientDocumentControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockFileStorageService = new Mock<FileStorageService>(Mock.Of<ILogger<FileStorageService>>());
        _mockPermissionService = new Mock<PermissionService>(_context);
        _controller = new PatientDocumentController(_context, _mockFileStorageService.Object, _mockPermissionService.Object);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsView_WhenPatientExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Index(patient.PatientId);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Index_ReturnsNotFound_WhenPatientDoesNotExist()
    {
        // Act
        var result = await _controller.Index(999);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    #endregion
}

