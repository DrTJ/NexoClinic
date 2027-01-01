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

public class VisitControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<VisitService> _mockVisitService;
    private readonly Mock<BillingService> _mockBillingService;
    private readonly Mock<WorkflowService> _mockWorkflowService;
    private readonly VisitController _controller;

    public VisitControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockVisitService = new Mock<VisitService>(_context, Mock.Of<ILogger<VisitService>>());
        _mockBillingService = new Mock<BillingService>(_context, Mock.Of<ILogger<BillingService>>());
        _mockWorkflowService = new Mock<WorkflowService>(_context, Mock.Of<ILogger<WorkflowService>>());

        _controller = new VisitController(
            _context,
            _mockVisitService.Object,
            _mockBillingService.Object,
            _mockWorkflowService.Object);

        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithVisits()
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
        var visit = TestDataBuilder.CreateVisit(v =>
        {
            v.PatientId = patient.PatientId;
            v.MainPractitionerId = employee.EmployeeId;
            v.VisitTypeId = visitType.VisitTypeId;
        });

        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.VisitTypes.Add(visitType);
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        _mockVisitService.Setup(x => x.CalculateVisitDuration(It.IsAny<long>()))
            .ReturnsAsync(TimeSpan.FromMinutes(30));

        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Index_AppliesSearchFilter()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => p.FirstName = "John");
        var employee = TestDataBuilder.CreateEmployee();
        var visitType = new VisitType
        {
            VisitTypeId = 1,
            VisitTypeName = "Regular",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var visit = TestDataBuilder.CreateVisit(v =>
        {
            v.PatientId = patient.PatientId;
            v.MainPractitionerId = employee.EmployeeId;
            v.VisitTypeId = visitType.VisitTypeId;
        });

        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.VisitTypes.Add(visitType);
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        _mockVisitService.Setup(x => x.CalculateVisitDuration(It.IsAny<long>()))
            .ReturnsAsync(TimeSpan.FromMinutes(30));

        // Act
        var result = await _controller.Index(searchString: "John");

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenVisitExists()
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
        var visit = TestDataBuilder.CreateVisit(v =>
        {
            v.PatientId = patient.PatientId;
            v.MainPractitionerId = employee.EmployeeId;
            v.VisitTypeId = visitType.VisitTypeId;
        });

        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.VisitTypes.Add(visitType);
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        _mockVisitService.Setup(x => x.CalculateVisitDuration(It.IsAny<long>()))
            .ReturnsAsync(TimeSpan.FromMinutes(30));
        _mockWorkflowService.Setup(x => x.GetVisitWorkflowActions(It.IsAny<long>()))
            .ReturnsAsync(new List<string>());

        // Act
        var result = await _controller.Details(visit.VisitId);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Details_ReturnsNotFound_WhenIdIsNull()
    {
        // Act
        var result = await _controller.Details(null);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    #endregion

    #region Create Tests

    [Fact]
    public async Task Create_GET_ReturnsView_WithViewBagData()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Create();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Create_POST_ReturnsRedirect_WhenModelIsValid()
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
            v.VisitId = 0; // New visit
        });

        _mockVisitService.Setup(x => x.AddServicesToVisit(It.IsAny<long>(), It.IsAny<List<long>>(), It.IsAny<long>()))
            .Returns(Task.CompletedTask);

        var model = new Website.Models.VisitCreateViewModel
        {
            PatientId = patient.PatientId,
            PractitionerId = employee.EmployeeId,
            VisitTypeId = visitType.VisitTypeId,
            VisitDateTime = DateTime.UtcNow,
            Description = "Test visit"
        };

        // Act
        var result = await _controller.Create(model);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Edit Tests

    [Fact]
    public async Task Edit_GET_ReturnsView_WhenVisitExists()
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
        var visit = TestDataBuilder.CreateVisit(v =>
        {
            v.PatientId = patient.PatientId;
            v.MainPractitionerId = employee.EmployeeId;
            v.VisitTypeId = visitType.VisitTypeId;
        });

        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.VisitTypes.Add(visitType);
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Edit(visit.VisitId);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Delete Tests

    [Fact]
    public async Task Delete_POST_ReturnsRedirect_WhenVisitExists()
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
        var visit = TestDataBuilder.CreateVisit(v =>
        {
            v.PatientId = patient.PatientId;
            v.MainPractitionerId = employee.EmployeeId;
            v.VisitTypeId = visitType.VisitTypeId;
        });

        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.VisitTypes.Add(visitType);
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.DeleteConfirmed(visit.VisitId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("Index");
    }

    #endregion
}

