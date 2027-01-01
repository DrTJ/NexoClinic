using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Api;
using RoyaClinic.Website.Models.Api;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.Api;

public class VisitsControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<ILogger<VisitsController>> _mockLogger;
    private readonly Mock<IWebHostEnvironment> _mockWebHostEnvironment;
    private readonly VisitsController _controller;

    public VisitsControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockLogger = ControllerTestHelpers.CreateMockLogger<VisitsController>();
        _mockWebHostEnvironment = new Mock<IWebHostEnvironment>();
        _mockWebHostEnvironment.Setup(x => x.IsDevelopment()).Returns(false);

        _controller = new VisitsController(_context, _mockLogger.Object);

        // Setup HttpContext for accessing RequestServices
        var httpContext = new Mock<HttpContext>();
        var serviceProvider = new Mock<IServiceProvider>();
        serviceProvider.Setup(x => x.GetService(typeof(IWebHostEnvironment)))
            .Returns(_mockWebHostEnvironment.Object);
        httpContext.Setup(x => x.RequestServices).Returns(serviceProvider.Object);
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext.Object
        };
    }

    #region GetVisits Tests

    [Fact]
    public async Task GetVisits_ReturnsOk_WithVisits()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var visitType = new VisitType
        {
            VisitTypeId = 1,
            VisitTypeName = "Regular",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var service = TestDataBuilder.CreateService();

        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.VisitTypes.Add(visitType);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var visit = TestDataBuilder.CreateVisit(v =>
        {
            v.PatientId = patient.PatientId;
            v.MainPractitionerId = employee.EmployeeId;
            v.VisitTypeId = visitType.VisitTypeId;
        });
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.GetVisits();

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<IEnumerable<VisitDto>>;
        response.Should().NotBeNull();
        response!.Success.Should().BeTrue();
        response.Data.Should().NotBeNull();
        response.Data!.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetVisits_ReturnsOk_WithFilteredByPatientId()
    {
        // Arrange
        var patient1 = TestDataBuilder.CreatePatient();
        var patient2 = TestDataBuilder.CreatePatient(p => p.PatientId = 2);
        var employee = TestDataBuilder.CreateEmployee();
        var visitType = new VisitType
        {
            VisitTypeId = 1,
            VisitTypeName = "Regular",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var service = TestDataBuilder.CreateService();

        _context.Patients.AddRange(patient1, patient2);
        _context.Employees.Add(employee);
        _context.VisitTypes.Add(visitType);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var visit1 = TestDataBuilder.CreateVisit(v =>
        {
            v.PatientId = patient1.PatientId;
            v.MainPractitionerId = employee.EmployeeId;
            v.VisitTypeId = visitType.VisitTypeId;
        });
        var visit2 = TestDataBuilder.CreateVisit(v =>
        {
            v.VisitId = 2;
            v.PatientId = patient2.PatientId;
            v.MainPractitionerId = employee.EmployeeId;
            v.VisitTypeId = visitType.VisitTypeId;
        });
        _context.Visits.AddRange(visit1, visit2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.GetVisits(patient1.PatientId);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<IEnumerable<VisitDto>>;
        response.Should().NotBeNull();
        response!.Data.Should().HaveCount(1);
        response.Data!.First().PatientId.Should().Be(patient1.PatientId);
    }

    [Fact]
    public async Task GetVisits_ReturnsStatusCode500_WhenExceptionOccurs()
    {
        // Arrange
        _context.Dispose(); // Dispose to cause exception

        // Act
        var result = await _controller.GetVisits();

        // Assert
        result.Should().BeOfType<ObjectResult>();
        var objectResult = result as ObjectResult;
        objectResult!.StatusCode.Should().Be(500);
    }

    #endregion

    #region GetVisit Tests

    [Fact]
    public async Task GetVisit_ReturnsOk_WhenVisitExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var visitType = new VisitType
        {
            VisitTypeId = 1,
            VisitTypeName = "Regular",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var service = TestDataBuilder.CreateService();

        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.VisitTypes.Add(visitType);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var visit = TestDataBuilder.CreateVisit(v =>
        {
            v.PatientId = patient.PatientId;
            v.MainPractitionerId = employee.EmployeeId;
            v.VisitTypeId = visitType.VisitTypeId;
        });
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.GetVisit(visit.VisitId);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<VisitDto>;
        response.Should().NotBeNull();
        response!.Success.Should().BeTrue();
        response.Data.Should().NotBeNull();
        response.Data!.VisitId.Should().Be(visit.VisitId);
    }

    [Fact]
    public async Task GetVisit_ReturnsNotFound_WhenVisitDoesNotExist()
    {
        // Act
        var result = await _controller.GetVisit(999);

        // Assert
        result.Should().BeOfType<NotFoundObjectResult>();
        var notFound = result as NotFoundObjectResult;
        var response = notFound!.Value as ApiResponse<VisitDto>;
        response.Should().NotBeNull();
        response!.Success.Should().BeFalse();
        response.Message.Should().Be("Visit not found");
    }

    [Fact]
    public async Task GetVisit_ReturnsStatusCode500_WhenExceptionOccurs()
    {
        // Arrange
        _context.Dispose(); // Dispose to cause exception

        // Act
        var result = await _controller.GetVisit(1);

        // Assert
        result.Should().BeOfType<ObjectResult>();
        var objectResult = result as ObjectResult;
        objectResult!.StatusCode.Should().Be(500);
    }

    #endregion

    #region CreateVisit Tests

    [Fact]
    public async Task CreateVisit_ReturnsCreated_WhenDataIsValid()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var visitType = new VisitType
        {
            VisitTypeId = 1,
            VisitTypeName = "Regular",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var service = TestDataBuilder.CreateService();

        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.VisitTypes.Add(visitType);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var createDto = new CreateVisitDto
        {
            PatientId = patient.PatientId,
            EmployeeId = employee.EmployeeId,
            VisitTypeId = visitType.VisitTypeId,
            VisitDate = DateTime.UtcNow,
            Diagnosis = "Test diagnosis",
            Treatment = "Test treatment",
            Notes = "Test notes",
            DurationMinutes = 60,
            Services = new List<CreateVisitServiceDto>
            {
                new CreateVisitServiceDto
                {
                    ServiceId = service.ServiceId,
                    Notes = "Service notes"
                }
            }
        };

        // Act
        var result = await _controller.CreateVisit(createDto);

        // Assert
        result.Should().BeOfType<CreatedAtActionResult>();
        var createdResult = result as CreatedAtActionResult;
        var response = createdResult!.Value as ApiResponse<VisitDto>;
        response.Should().NotBeNull();
        response!.Success.Should().BeTrue();
        response.Message.Should().Be("Visit created");

        var createdVisit = await _context.Visits.FirstOrDefaultAsync();
        createdVisit.Should().NotBeNull();
        createdVisit!.PatientId.Should().Be(patient.PatientId);
        createdVisit.Diagnosis.Should().Be("Test diagnosis");

        var visitService = await _context.PatientVisitServices.FirstOrDefaultAsync();
        visitService.Should().NotBeNull();
        visitService!.ServiceId.Should().Be(service.ServiceId);
    }

    [Fact]
    public async Task CreateVisit_ReturnsBadRequest_WhenModelStateIsInvalid()
    {
        // Arrange
        var createDto = new CreateVisitDto();
        _controller.ModelState.AddModelError("PatientId", "Patient ID is required");

        // Act
        var result = await _controller.CreateVisit(createDto);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequest = result as BadRequestObjectResult;
        var response = badRequest!.Value as ApiResponse<VisitDto>;
        response.Should().NotBeNull();
        response!.Success.Should().BeFalse();
        response.Message.Should().Be("Invalid data");
    }

    [Fact]
    public async Task CreateVisit_CreatesVisitServices_WhenServicesProvided()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var visitType = new VisitType
        {
            VisitTypeId = 1,
            VisitTypeName = "Regular",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var service1 = TestDataBuilder.CreateService();
        var service2 = TestDataBuilder.CreateService(s => s.ServiceId = 2);

        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.VisitTypes.Add(visitType);
        _context.Services.AddRange(service1, service2);
        await _context.SaveChangesAsync();

        var createDto = new CreateVisitDto
        {
            PatientId = patient.PatientId,
            EmployeeId = employee.EmployeeId,
            VisitTypeId = visitType.VisitTypeId,
            VisitDate = DateTime.UtcNow,
            Services = new List<CreateVisitServiceDto>
            {
                new CreateVisitServiceDto { ServiceId = service1.ServiceId },
                new CreateVisitServiceDto { ServiceId = service2.ServiceId }
            }
        };

        // Act
        var result = await _controller.CreateVisit(createDto);

        // Assert
        result.Should().BeOfType<CreatedAtActionResult>();
        var visitServices = await _context.PatientVisitServices.ToListAsync();
        visitServices.Should().HaveCount(2);
    }

    [Fact]
    public async Task CreateVisit_ReturnsStatusCode500_WhenExceptionOccurs()
    {
        // Arrange
        _context.Dispose(); // Dispose to cause exception
        var createDto = new CreateVisitDto
        {
            PatientId = 1,
            EmployeeId = 1,
            VisitTypeId = 1,
            VisitDate = DateTime.UtcNow
        };

        // Act
        var result = await _controller.CreateVisit(createDto);

        // Assert
        result.Should().BeOfType<ObjectResult>();
        var objectResult = result as ObjectResult;
        objectResult!.StatusCode.Should().Be(500);
    }

    #endregion

    #region UpdateVisit Tests

    [Fact]
    public async Task UpdateVisit_ReturnsOk_WhenUpdateIsSuccessful()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var visitType = new VisitType
        {
            VisitTypeId = 1,
            VisitTypeName = "Regular",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };

        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.VisitTypes.Add(visitType);
        await _context.SaveChangesAsync();

        var visit = TestDataBuilder.CreateVisit(v =>
        {
            v.PatientId = patient.PatientId;
            v.MainPractitionerId = employee.EmployeeId;
            v.VisitTypeId = visitType.VisitTypeId;
            v.Diagnosis = "Original diagnosis";
        });
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        var updateDto = new UpdateVisitDto
        {
            Diagnosis = "Updated diagnosis",
            Treatment = "Updated treatment",
            Notes = "Updated notes"
        };

        // Act
        var result = await _controller.UpdateVisit(visit.VisitId, updateDto);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<bool>;
        response.Should().NotBeNull();
        response!.Success.Should().BeTrue();
        response.Message.Should().Be("Visit updated");

        var updatedVisit = await _context.Visits.FindAsync(visit.VisitId);
        updatedVisit.Should().NotBeNull();
        updatedVisit!.Diagnosis.Should().Be("Updated diagnosis");
        updatedVisit.Treatment.Should().Be("Updated treatment");
        updatedVisit.AdditionalNotes.Should().Be("Updated notes");
    }

    [Fact]
    public async Task UpdateVisit_ReturnsNotFound_WhenVisitDoesNotExist()
    {
        // Arrange
        var updateDto = new UpdateVisitDto { Diagnosis = "Updated diagnosis" };

        // Act
        var result = await _controller.UpdateVisit(999, updateDto);

        // Assert
        result.Should().BeOfType<NotFoundObjectResult>();
        var notFound = result as NotFoundObjectResult;
        var response = notFound!.Value as ApiResponse<VisitDto>;
        response.Should().NotBeNull();
        response!.Success.Should().BeFalse();
    }

    [Fact]
    public async Task UpdateVisit_OnlyUpdatesProvidedFields()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var visitType = new VisitType
        {
            VisitTypeId = 1,
            VisitTypeName = "Regular",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };

        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.VisitTypes.Add(visitType);
        await _context.SaveChangesAsync();

        var originalDiagnosis = "Original diagnosis";
        var visit = TestDataBuilder.CreateVisit(v =>
        {
            v.PatientId = patient.PatientId;
            v.MainPractitionerId = employee.EmployeeId;
            v.VisitTypeId = visitType.VisitTypeId;
            v.Diagnosis = originalDiagnosis;
        });
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        var updateDto = new UpdateVisitDto
        {
            DurationMinutes = 90
            // Diagnosis not provided
        };

        // Act
        var result = await _controller.UpdateVisit(visit.VisitId, updateDto);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var updatedVisit = await _context.Visits.FindAsync(visit.VisitId);
        updatedVisit.Should().NotBeNull();
        updatedVisit!.Diagnosis.Should().Be(originalDiagnosis); // Should remain unchanged
        updatedVisit.VisitDuration.Should().Be(90);
    }

    [Fact]
    public async Task UpdateVisit_ReturnsStatusCode500_WhenExceptionOccurs()
    {
        // Arrange
        _context.Dispose(); // Dispose to cause exception
        var updateDto = new UpdateVisitDto { Diagnosis = "Updated diagnosis" };

        // Act
        var result = await _controller.UpdateVisit(1, updateDto);

        // Assert
        result.Should().BeOfType<ObjectResult>();
        var objectResult = result as ObjectResult;
        objectResult!.StatusCode.Should().Be(500);
    }

    #endregion

    public void Dispose()
    {
        _context?.Dispose();
    }
}

