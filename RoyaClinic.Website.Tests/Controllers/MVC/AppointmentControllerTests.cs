using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Helpers;
using RoyaClinic.Website.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using System.Security.Claims;
using Xunit;
using AppointmentStatus = RoyaClinic.Website.Controllers.AppointmentStatus;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class AppointmentControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<WorkflowService> _mockWorkflowService;
    private readonly Mock<AppointmentService> _mockAppointmentService;
    private readonly Mock<ExportService> _mockExportService;
    private readonly Mock<ClinicBranchService> _mockClinicBranchService;
    private readonly AppointmentController _controller;

    public AppointmentControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockWorkflowService = new Mock<WorkflowService>(
            _context,
            Mock.Of<VisitService>(),
            Mock.Of<BillingService>());
        _mockAppointmentService = new Mock<AppointmentService>(
            _context,
            Mock.Of<AuditService>());
        _mockExportService = new Mock<ExportService>(_context);
        _mockClinicBranchService = new Mock<ClinicBranchService>(
            _context,
            Mock.Of<Microsoft.AspNetCore.Http.IHttpContextAccessor>());

        _controller = new AppointmentController(
            _context,
            _mockWorkflowService.Object,
            _mockAppointmentService.Object,
            _mockExportService.Object,
            _mockClinicBranchService.Object);

        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithAppointments()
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

        _mockClinicBranchService.Setup(x => x.ApplyClinicBranchFilter(It.IsAny<IQueryable<Appointment>>()))
            .Returns((IQueryable<Appointment> q) => q);

        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as List<Appointment>;
        model.Should().NotBeNull();
    }

    [Fact]
    public async Task Index_WithSearchString_FiltersAppointments()
    {
        // Arrange
        var patient1 = TestDataBuilder.CreatePatient(p => p.FirstName = "John");
        var patient2 = TestDataBuilder.CreatePatient(p =>
        {
            p.PatientId = 2;
            p.FirstName = "Jane";
        });
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        _context.Patients.AddRange(patient1, patient2);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var appointment1 = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient1.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
        });
        var appointment2 = TestDataBuilder.CreateAppointment(a =>
        {
            a.AppointmentId = 2;
            a.PatientId = patient2.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
        });
        _context.Appointments.AddRange(appointment1, appointment2);
        await _context.SaveChangesAsync();

        _mockClinicBranchService.Setup(x => x.ApplyClinicBranchFilter(It.IsAny<IQueryable<Appointment>>()))
            .Returns((IQueryable<Appointment> q) => q);

        // Act
        var result = await _controller.Index("John");

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Index_WithStatusFilter_FiltersAppointments()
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
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        _mockClinicBranchService.Setup(x => x.ApplyClinicBranchFilter(It.IsAny<IQueryable<Appointment>>()))
            .Returns((IQueryable<Appointment> q) => q);

        // Act
        var result = await _controller.Index(null, "Scheduled");

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Index_WithDateFilter_FiltersAppointments()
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
            a.StartTime = DateTime.Today.AddHours(10);
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        _mockClinicBranchService.Setup(x => x.ApplyClinicBranchFilter(It.IsAny<IQueryable<Appointment>>()))
            .Returns((IQueryable<Appointment> q) => q);

        // Act
        var result = await _controller.Index(null, null, DateTime.Today);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenAppointmentExists()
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

        var workflowActions = new List<string> { "CreateVisit", "GenerateBill" };
        _mockWorkflowService.Setup(x => x.GetAppointmentWorkflowActions(appointment.AppointmentId))
            .ReturnsAsync(workflowActions);

        // Act
        var result = await _controller.Details(appointment.AppointmentId);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as Appointment;
        model.Should().NotBeNull();
        model!.AppointmentId.Should().Be(appointment.AppointmentId);
    }

    [Fact]
    public async Task Details_ReturnsNotFound_WhenIdIsNull()
    {
        // Act
        var result = await _controller.Details(null);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Details_ReturnsNotFound_WhenAppointmentDoesNotExist()
    {
        // Act
        var result = await _controller.Details(999);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    #endregion

    #region Create Tests

    [Fact]
    public void Create_GET_ReturnsView_WithViewBagData()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        _context.SaveChanges();

        // Act
        var result = _controller.Create();

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        viewResult!.ViewBag.Patients.Should().NotBeNull();
        viewResult.ViewBag.Employees.Should().NotBeNull();
        viewResult.ViewBag.Services.Should().NotBeNull();
    }

    [Fact]
    public async Task Create_POST_WithValidModel_CreatesAppointmentAndRedirects()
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
            a.AppointmentId = 0;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
        });

        // Act
        var result = await _controller.Create(appointment);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be(nameof(AppointmentController.Index));

        var createdAppointment = await _context.Appointments.FirstOrDefaultAsync(a => a.PatientId == patient.PatientId);
        createdAppointment.Should().NotBeNull();
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    [Fact]
    public async Task Create_POST_WithInvalidModel_ReturnsView()
    {
        // Arrange
        var appointment = TestDataBuilder.CreateAppointment();
        appointment.PatientId = 0; // Invalid
        _controller.ModelState.AddModelError("PatientId", "Patient is required");

        // Act
        var result = await _controller.Create(appointment);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        viewResult!.Model.Should().Be(appointment);
    }

    #endregion

    #region Edit Tests

    [Fact]
    public async Task Edit_GET_ReturnsView_WhenAppointmentExists()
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
        var result = await _controller.Edit(appointment.AppointmentId);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as Appointment;
        model.Should().NotBeNull();
        model!.AppointmentId.Should().Be(appointment.AppointmentId);
    }

    [Fact]
    public async Task Edit_GET_ReturnsNotFound_WhenIdIsNull()
    {
        // Act
        var result = await _controller.Edit(null);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Edit_POST_WithValidModel_UpdatesAppointmentAndRedirects()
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

        appointment.PatientNotes = "Updated notes";

        // Act
        var result = await _controller.Edit(appointment.AppointmentId, appointment);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be(nameof(AppointmentController.Index));

        var updatedAppointment = await _context.Appointments.FindAsync(appointment.AppointmentId);
        updatedAppointment!.PatientNotes.Should().Be("Updated notes");
        updatedAppointment.UpdatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    [Fact]
    public async Task Edit_POST_WithMismatchedId_ReturnsNotFound()
    {
        // Arrange
        var appointment = TestDataBuilder.CreateAppointment();

        // Act
        var result = await _controller.Edit(999, appointment);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    #endregion

    #region Delete Tests

    [Fact]
    public async Task Delete_GET_ReturnsView_WhenAppointmentExists()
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
        var result = await _controller.Delete(appointment.AppointmentId);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as Appointment;
        model.Should().NotBeNull();
    }

    [Fact]
    public async Task Delete_POST_DeletesAppointmentAndRedirects()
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
        var result = await _controller.DeleteConfirmed(appointment.AppointmentId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be(nameof(AppointmentController.Index));

        var deletedAppointment = await _context.Appointments.FindAsync(appointment.AppointmentId);
        deletedAppointment.Should().BeNull();
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    #endregion

    #region Cancel Tests

    [Fact]
    public async Task Cancel_POST_CancelsAppointmentAndRedirects()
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
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Cancel(appointment.AppointmentId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var cancelledAppointment = await _context.Appointments.FindAsync(appointment.AppointmentId);
        cancelledAppointment!.AppointmentStatusId.Should().Be(AppointmentStatus.Cancelled_4);
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    #endregion

    #region Complete Tests

    [Fact]
    public async Task Complete_POST_CompletesAppointmentAndRedirects()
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
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Complete(appointment.AppointmentId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var completedAppointment = await _context.Appointments.FindAsync(appointment.AppointmentId);
        completedAppointment!.AppointmentStatusId.Should().Be(AppointmentStatus.Completed_2);
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    #endregion

    #region CreateVisit Tests

    [Fact]
    public async Task CreateVisit_POST_WithValidAppointment_CreatesVisitAndRedirects()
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

        var visitResult = new WorkflowService.WorkflowResult<WorkflowService.VisitResult>
        {
            IsSuccess = true,
            Message = "Visit created successfully",
            Data = new WorkflowService.VisitResult
            {
                VisitId = 1,
                AppointmentId = appointment.AppointmentId,
                PatientId = patient.PatientId
            }
        };

        _mockWorkflowService.Setup(x => x.ConvertAppointmentToVisit(appointment.AppointmentId, It.IsAny<long>()))
            .ReturnsAsync(visitResult);

        // Act
        var result = await _controller.CreateVisit(appointment.AppointmentId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("Details");
        redirectResult.ControllerName.Should().Be("Visit");
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    [Fact]
    public async Task CreateVisit_POST_WithInvalidAppointment_ReturnsError()
    {
        // Arrange
        var visitResult = new WorkflowService.WorkflowResult<WorkflowService.VisitResult>
        {
            IsSuccess = false,
            ErrorMessage = "Appointment cannot be converted to visit"
        };

        _mockWorkflowService.Setup(x => x.ConvertAppointmentToVisit(It.IsAny<long>(), It.IsAny<long>()))
            .ReturnsAsync(visitResult);

        // Act
        var result = await _controller.CreateVisit(999);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("Details");
        _controller.TempData["ErrorMessage"].Should().NotBeNull();
    }

    #endregion

    #region GenerateBill Tests

    [Fact]
    public async Task GenerateBill_POST_WithValidAppointment_GeneratesBillAndRedirects()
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

        var billResult = new WorkflowService.WorkflowResult<WorkflowService.BillResult>
        {
            IsSuccess = true,
            Message = "Bill created successfully",
            Data = new WorkflowService.BillResult
            {
                BillId = 1,
                BillNumber = "BILL-001",
                AppointmentId = appointment.AppointmentId,
                TotalCost = 100000m
            }
        };

        _mockWorkflowService.Setup(x => x.GenerateBillFromAppointment(appointment.AppointmentId, It.IsAny<long>()))
            .ReturnsAsync(billResult);

        // Act
        var result = await _controller.GenerateBill(appointment.AppointmentId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("Details");
        redirectResult.ControllerName.Should().Be("Bill");
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    #endregion

    #region Calendar Tests

    [Fact]
    public async Task Calendar_ReturnsView_WithAppointments()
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
            a.StartTime = DateTime.Today.AddHours(10);
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Calendar(DateTime.Today, "monthly");

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as List<Appointment>;
        model.Should().NotBeNull();
    }

    [Fact]
    public async Task Calendar_WithWeeklyView_ReturnsView()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Calendar(DateTime.Today, "weekly");

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Weekly_ReturnsCalendarView()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Weekly(DateTime.Today);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region CreateRecurring Tests

    [Fact]
    public void CreateRecurring_GET_ReturnsView_WithViewData()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        var room = TestDataBuilder.CreateRoom();
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        _context.Rooms.Add(room);
        _context.SaveChanges();

        // Act
        var result = _controller.CreateRecurring();

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        viewResult!.ViewData["Patients"].Should().NotBeNull();
        viewResult.ViewData["Employees"].Should().NotBeNull();
        viewResult.ViewData["Services"].Should().NotBeNull();
        viewResult.ViewData["Rooms"].Should().NotBeNull();
    }

    [Fact]
    public async Task CreateRecurring_POST_WithValidModel_CreatesRecurringAppointments()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        var room = TestDataBuilder.CreateRoom();
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();

        var model = new AppointmentRecurrenceViewModel
        {
            PatientId = patient.PatientId,
            EmployeeId = employee.EmployeeId,
            ServiceId = service.ServiceId,
            RoomId = room.RoomId,
            StartDate = DateOnly.FromDateTime(DateTime.Today.AddDays(7)),
            StartTime = TimeOnly.FromDateTime(DateTime.Today.AddHours(10)),
            RecurrencePattern = "Weekly",
            Interval = 1,
            EndDate = DateOnly.FromDateTime(DateTime.Today.AddDays(21))
        };

        var conflicts = new List<string>();
        _mockAppointmentService.Setup(x => x.DetectConflicts(It.IsAny<Appointment>()))
            .ReturnsAsync(conflicts);

        var createdIds = new List<long> { 2, 3, 4 };
        _mockAppointmentService.Setup(x => x.CreateRecurringAppointments(It.IsAny<Appointment>(), It.IsAny<AppointmentRecurrence>(), It.IsAny<long>()))
            .ReturnsAsync(createdIds);

        // Act
        var result = await _controller.CreateRecurring(model);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be(nameof(AppointmentController.Index));
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    [Fact]
    public async Task CreateRecurring_POST_WithConflicts_ReturnsViewWithError()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        var room = TestDataBuilder.CreateRoom();
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();

        var model = new AppointmentRecurrenceViewModel
        {
            PatientId = patient.PatientId,
            EmployeeId = employee.EmployeeId,
            ServiceId = service.ServiceId,
            RoomId = room.RoomId,
            StartDate = DateOnly.FromDateTime(DateTime.Today.AddDays(7)),
            StartTime = TimeOnly.FromDateTime(DateTime.Today.AddHours(10)),
            RecurrencePattern = "Weekly",
            Interval = 1
        };

        var conflicts = new List<string> { "Room conflict", "Employee conflict" };
        _mockAppointmentService.Setup(x => x.DetectConflicts(It.IsAny<Appointment>()))
            .ReturnsAsync(conflicts);

        // Act
        var result = await _controller.CreateRecurring(model);

        // Assert
        result.Should().BeOfType<ViewResult>();
        _controller.ModelState.Should().ContainKey(string.Empty);
    }

    #endregion

    #region Reschedule Tests

    [Fact]
    public async Task Reschedule_GET_ReturnsView_WithViewModel()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        var room = TestDataBuilder.CreateRoom();
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();

        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.RoomId = room.RoomId;
            a.StartTime = DateTime.Today.AddHours(10);
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var timeSlots = new List<TimeOnly> { TimeOnly.FromDateTime(DateTime.Today.AddHours(11)) };
        var rooms = new List<Room> { room };
        _mockAppointmentService.Setup(x => x.GetAvailableTimeSlots(employee.EmployeeId, It.IsAny<DateTime>()))
            .ReturnsAsync(timeSlots);
        _mockAppointmentService.Setup(x => x.GetAvailableRooms(It.IsAny<DateTime>()))
            .ReturnsAsync(rooms);

        // Act
        var result = await _controller.Reschedule(appointment.AppointmentId);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as RescheduleViewModel;
        model.Should().NotBeNull();
        model!.AppointmentId.Should().Be(appointment.AppointmentId);
    }

    [Fact]
    public async Task Reschedule_POST_WithValidModel_ReschedulesAppointment()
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
            a.StartTime = DateTime.Today.AddHours(10);
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var model = new RescheduleViewModel
        {
            AppointmentId = appointment.AppointmentId,
            EmployeeId = employee.EmployeeId,
            NewDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
            NewTime = TimeOnly.FromDateTime(DateTime.Today.AddHours(14))
        };

        _mockAppointmentService.Setup(x => x.RescheduleAppointment(appointment.AppointmentId, model.NewDate, model.NewTime, It.IsAny<long>()))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.Reschedule(appointment.AppointmentId, model);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("Details");
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    [Fact]
    public async Task Reschedule_POST_WithConflicts_ReturnsViewWithError()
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
            a.StartTime = DateTime.Today.AddHours(10);
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var model = new RescheduleViewModel
        {
            AppointmentId = appointment.AppointmentId,
            EmployeeId = employee.EmployeeId,
            NewDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1)),
            NewTime = TimeOnly.FromDateTime(DateTime.Today.AddHours(14))
        };

        _mockAppointmentService.Setup(x => x.RescheduleAppointment(appointment.AppointmentId, model.NewDate, model.NewTime, It.IsAny<long>()))
            .ReturnsAsync(false);

        var timeSlots = new List<TimeOnly>();
        var rooms = new List<Room>();
        _mockAppointmentService.Setup(x => x.GetAvailableTimeSlots(employee.EmployeeId, It.IsAny<DateTime>()))
            .ReturnsAsync(timeSlots);
        _mockAppointmentService.Setup(x => x.GetAvailableRooms(It.IsAny<DateTime>()))
            .ReturnsAsync(rooms);

        // Act
        var result = await _controller.Reschedule(appointment.AppointmentId, model);

        // Assert
        result.Should().BeOfType<ViewResult>();
        _controller.ModelState.Should().ContainKey(string.Empty);
    }

    #endregion

    #region MarkNoShow Tests

    [Fact]
    public async Task MarkNoShow_POST_MarksAppointmentAsNoShow()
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

        var noShowReasonId = 1;
        _mockAppointmentService.Setup(x => x.MarkAsNoShow(appointment.AppointmentId, noShowReasonId, It.IsAny<long>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.MarkNoShow(appointment.AppointmentId, noShowReasonId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("Details");
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    #endregion

    #region AddToWaitlist Tests

    [Fact]
    public void AddToWaitlist_GET_ReturnsView_WithViewData()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        _context.SaveChanges();

        // Act
        var result = _controller.AddToWaitlist();

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        viewResult!.ViewData["Patients"].Should().NotBeNull();
        viewResult.ViewData["Services"].Should().NotBeNull();
        viewResult.ViewData["Employees"].Should().NotBeNull();
    }

    [Fact]
    public async Task AddToWaitlist_POST_WithValidModel_AddsToWaitlist()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var model = new WaitlistViewModel
        {
            PatientId = patient.PatientId,
            ServiceId = service.ServiceId,
            EmployeeId = employee.EmployeeId,
            PreferredDateFrom = DateOnly.FromDateTime(DateTime.Today.AddDays(7)),
            PreferredDateTo = DateOnly.FromDateTime(DateTime.Today.AddDays(14)),
            PreferredTimeFrom = TimeOnly.FromDateTime(DateTime.Today.AddHours(10)),
            PreferredTimeTo = TimeOnly.FromDateTime(DateTime.Today.AddHours(12)),
            Priority = 2,
            Notes = "Test waitlist"
        };

        _mockAppointmentService.Setup(x => x.AddToWaitlist(It.IsAny<Waitlist>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.AddToWaitlist(model);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("Index");
        redirectResult.ControllerName.Should().Be("Waitlist");
        _controller.TempData["SuccessMessage"].Should().NotBeNull();
    }

    [Fact]
    public async Task AddToWaitlist_POST_WithInvalidModel_ReturnsView()
    {
        // Arrange
        var model = new WaitlistViewModel
        {
            PatientId = 0, // Invalid
            Priority = 0 // Invalid
        };
        _controller.ModelState.AddModelError("PatientId", "Patient is required");

        // Act
        var result = await _controller.AddToWaitlist(model);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        viewResult!.Model.Should().Be(model);
    }

    #endregion

    #region Export Tests

    [Fact]
    public async Task Export_Excel_ReturnsFileResult()
    {
        // Arrange
        var fileBytes = new byte[] { 1, 2, 3, 4 };
        _mockExportService.Setup(x => x.ExportAppointmentsToExcel(It.IsAny<DateTime?>(), It.IsAny<DateTime?>()))
            .ReturnsAsync(fileBytes);

        // Act
        var result = await _controller.Export("excel");

        // Assert
        result.Should().BeOfType<FileResult>();
        var fileResult = result as FileResult;
        fileResult!.ContentType.Should().Be("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        fileResult.FileDownloadName.Should().Contain(".xlsx");
    }

    [Fact]
    public async Task Export_CSV_ReturnsFileResult()
    {
        // Arrange
        var fileBytes = new byte[] { 1, 2, 3, 4 };
        _mockExportService.Setup(x => x.ExportToCsv(It.IsAny<IQueryable<Appointment>>(), It.IsAny<string[]>(), It.IsAny<Func<Appointment, object[]>>()))
            .ReturnsAsync(fileBytes);

        // Act
        var result = await _controller.Export("csv");

        // Assert
        result.Should().BeOfType<FileResult>();
        var fileResult = result as FileResult;
        fileResult!.ContentType.Should().Be("text/csv");
        fileResult.FileDownloadName.Should().Contain(".csv");
    }

    [Fact]
    public async Task Export_PDF_ReturnsFileResult()
    {
        // Arrange
        var fileBytes = new byte[] { 1, 2, 3, 4 };
        _mockExportService.Setup(x => x.ExportToPdf(It.IsAny<IQueryable<Appointment>>(), It.IsAny<string>(), It.IsAny<string[]>(), It.IsAny<Func<Appointment, object[]>>()))
            .ReturnsAsync(fileBytes);

        // Act
        var result = await _controller.Export("pdf");

        // Assert
        result.Should().BeOfType<FileResult>();
        var fileResult = result as FileResult;
        fileResult!.ContentType.Should().Be("application/pdf");
        fileResult.FileDownloadName.Should().Contain(".pdf");
    }

    [Fact]
    public async Task Export_InvalidFormat_ReturnsBadRequest()
    {
        // Act
        var result = await _controller.Export("invalid");

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
    }

    #endregion

    public void Dispose()
    {
        _context?.Dispose();
    }
}

