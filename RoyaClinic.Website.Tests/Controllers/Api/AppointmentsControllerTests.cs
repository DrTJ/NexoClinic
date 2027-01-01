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
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.Api;

public class AppointmentsControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<AppointmentService> _mockAppointmentService;
    private readonly Mock<ILogger<AppointmentsController>> _mockLogger;
    private readonly Mock<IWebHostEnvironment> _mockWebHostEnvironment;
    private readonly AppointmentsController _controller;

    public AppointmentsControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockAppointmentService = new Mock<AppointmentService>(
            _context,
            Mock.Of<ILogger<AppointmentService>>(),
            Mock.Of<AuditService>());
        _mockLogger = ControllerTestHelpers.CreateMockLogger<AppointmentsController>();
        _mockWebHostEnvironment = new Mock<IWebHostEnvironment>();
        _mockWebHostEnvironment.Setup(x => x.IsDevelopment()).Returns(false);

        _controller = new AppointmentsController(_context, _mockAppointmentService.Object, _mockLogger.Object);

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

    #region GetAppointments Tests

    [Fact]
    public async Task GetAppointments_ReturnsOk_WithAppointments()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var status = TestDataBuilder.CreateAppointmentStatus();

        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.AppointmentStatuses.Add(status);
        await _context.SaveChangesAsync();

        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.ServiceId = service.ServiceId;
            a.EmployeeId = employee.EmployeeId;
            a.RoomId = room.RoomId;
            a.AppointmentStatusId = status.AppointmentStatusId;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.GetAppointments();

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<IEnumerable<AppointmentDto>>;
        response.Should().NotBeNull();
        response!.Success.Should().BeTrue();
        response.Data.Should().NotBeNull();
        response.Data!.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetAppointments_ReturnsOk_WithFilteredByDate()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var status = TestDataBuilder.CreateAppointmentStatus();

        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.AppointmentStatuses.Add(status);
        await _context.SaveChangesAsync();

        var targetDate = DateTime.UtcNow.AddDays(1).Date;
        var appointment1 = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.ServiceId = service.ServiceId;
            a.EmployeeId = employee.EmployeeId;
            a.RoomId = room.RoomId;
            a.AppointmentStatusId = status.AppointmentStatusId;
            a.StartTime = targetDate.AddHours(10);
        });
        var appointment2 = TestDataBuilder.CreateAppointment(a =>
        {
            a.AppointmentId = 2;
            a.PatientId = patient.PatientId;
            a.ServiceId = service.ServiceId;
            a.EmployeeId = employee.EmployeeId;
            a.RoomId = room.RoomId;
            a.AppointmentStatusId = status.AppointmentStatusId;
            a.StartTime = targetDate.AddDays(1).AddHours(10);
        });
        _context.Appointments.AddRange(appointment1, appointment2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.GetAppointments(targetDate);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<IEnumerable<AppointmentDto>>;
        response.Should().NotBeNull();
        response!.Data.Should().HaveCount(1);
        response.Data!.First().StartTime.Date.Should().Be(targetDate);
    }

    [Fact]
    public async Task GetAppointments_ReturnsOk_WithFilteredByStatus()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var status1 = TestDataBuilder.CreateAppointmentStatus(s => s.AppointmentStatusTitle = "Scheduled");
        var status2 = TestDataBuilder.CreateAppointmentStatus(s =>
        {
            s.AppointmentStatusId = 2;
            s.AppointmentStatusTitle = "Completed";
        });

        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.AppointmentStatuses.AddRange(status1, status2);
        await _context.SaveChangesAsync();

        var appointment1 = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.ServiceId = service.ServiceId;
            a.EmployeeId = employee.EmployeeId;
            a.RoomId = room.RoomId;
            a.AppointmentStatusId = status1.AppointmentStatusId;
        });
        var appointment2 = TestDataBuilder.CreateAppointment(a =>
        {
            a.AppointmentId = 2;
            a.PatientId = patient.PatientId;
            a.ServiceId = service.ServiceId;
            a.EmployeeId = employee.EmployeeId;
            a.RoomId = room.RoomId;
            a.AppointmentStatusId = status2.AppointmentStatusId;
        });
        _context.Appointments.AddRange(appointment1, appointment2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.GetAppointments(null, "Scheduled");

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<IEnumerable<AppointmentDto>>;
        response.Should().NotBeNull();
        response!.Data.Should().HaveCount(1);
        response.Data!.First().StatusName.Should().Be("Scheduled");
    }

    [Fact]
    public async Task GetAppointments_ReturnsStatusCode500_WhenExceptionOccurs()
    {
        // Arrange
        _context.Dispose(); // Dispose to cause exception

        // Act
        var result = await _controller.GetAppointments();

        // Assert
        result.Should().BeOfType<ObjectResult>();
        var objectResult = result as ObjectResult;
        objectResult!.StatusCode.Should().Be(500);
    }

    #endregion

    #region GetAppointment Tests

    [Fact]
    public async Task GetAppointment_ReturnsOk_WhenAppointmentExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var status = TestDataBuilder.CreateAppointmentStatus();

        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.AppointmentStatuses.Add(status);
        await _context.SaveChangesAsync();

        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.ServiceId = service.ServiceId;
            a.EmployeeId = employee.EmployeeId;
            a.RoomId = room.RoomId;
            a.AppointmentStatusId = status.AppointmentStatusId;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.GetAppointment(appointment.AppointmentId);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<AppointmentDto>;
        response.Should().NotBeNull();
        response!.Success.Should().BeTrue();
        response.Data.Should().NotBeNull();
        response.Data!.AppointmentId.Should().Be(appointment.AppointmentId);
    }

    [Fact]
    public async Task GetAppointment_ReturnsNotFound_WhenAppointmentDoesNotExist()
    {
        // Act
        var result = await _controller.GetAppointment(999);

        // Assert
        result.Should().BeOfType<NotFoundObjectResult>();
        var notFound = result as NotFoundObjectResult;
        var response = notFound!.Value as ApiResponse<AppointmentDto>;
        response.Should().NotBeNull();
        response!.Success.Should().BeFalse();
        response.Message.Should().Be("Appointment not found");
    }

    [Fact]
    public async Task GetAppointment_ReturnsStatusCode500_WhenExceptionOccurs()
    {
        // Arrange
        _context.Dispose(); // Dispose to cause exception

        // Act
        var result = await _controller.GetAppointment(1);

        // Assert
        result.Should().BeOfType<ObjectResult>();
        var objectResult = result as ObjectResult;
        objectResult!.StatusCode.Should().Be(500);
    }

    #endregion

    #region CreateAppointment Tests

    [Fact]
    public async Task CreateAppointment_ReturnsCreated_WhenDataIsValid()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();

        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();

        var createDto = new CreateAppointmentDto
        {
            PatientId = patient.PatientId,
            ServiceId = service.ServiceId,
            StartTime = DateTime.UtcNow.AddDays(1),
            EmployeeId = employee.EmployeeId,
            RoomId = room.RoomId,
            Notes = "Test notes"
        };

        // Act
        var result = await _controller.CreateAppointment(createDto);

        // Assert
        result.Should().BeOfType<CreatedAtActionResult>();
        var createdResult = result as CreatedAtActionResult;
        var response = createdResult!.Value as ApiResponse<AppointmentDto>;
        response.Should().NotBeNull();
        response!.Success.Should().BeTrue();
        response.Message.Should().Be("Appointment created");

        var createdAppointment = await _context.Appointments.FirstOrDefaultAsync();
        createdAppointment.Should().NotBeNull();
        createdAppointment!.PatientId.Should().Be(patient.PatientId);
    }

    [Fact]
    public async Task CreateAppointment_ReturnsBadRequest_WhenModelStateIsInvalid()
    {
        // Arrange
        var createDto = new CreateAppointmentDto();
        _controller.ModelState.AddModelError("PatientId", "Patient ID is required");

        // Act
        var result = await _controller.CreateAppointment(createDto);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequest = result as BadRequestObjectResult;
        var response = badRequest!.Value as ApiResponse<AppointmentDto>;
        response.Should().NotBeNull();
        response!.Success.Should().BeFalse();
        response.Message.Should().Be("Invalid data");
    }

    [Fact]
    public async Task CreateAppointment_SetsEndTime_BasedOnServiceDuration()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService(s => s.Duration = 90);
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();

        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        await _context.SaveChangesAsync();

        var startTime = DateTime.UtcNow.AddDays(1);
        var createDto = new CreateAppointmentDto
        {
            PatientId = patient.PatientId,
            ServiceId = service.ServiceId,
            StartTime = startTime,
            EmployeeId = employee.EmployeeId,
            RoomId = room.RoomId
        };

        // Act
        var result = await _controller.CreateAppointment(createDto);

        // Assert
        result.Should().BeOfType<CreatedAtActionResult>();
        var createdAppointment = await _context.Appointments.FirstOrDefaultAsync();
        createdAppointment.Should().NotBeNull();
        createdAppointment!.EndTime.Should().Be(startTime.AddMinutes(90));
    }

    [Fact]
    public async Task CreateAppointment_ReturnsStatusCode500_WhenExceptionOccurs()
    {
        // Arrange
        _context.Dispose(); // Dispose to cause exception
        var createDto = new CreateAppointmentDto
        {
            PatientId = 1,
            ServiceId = 1,
            StartTime = DateTime.UtcNow.AddDays(1)
        };

        // Act
        var result = await _controller.CreateAppointment(createDto);

        // Assert
        result.Should().BeOfType<ObjectResult>();
        var objectResult = result as ObjectResult;
        objectResult!.StatusCode.Should().Be(500);
    }

    #endregion

    #region UpdateAppointment Tests

    [Fact]
    public async Task UpdateAppointment_ReturnsOk_WhenUpdateIsSuccessful()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var status = TestDataBuilder.CreateAppointmentStatus();

        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.AppointmentStatuses.Add(status);
        await _context.SaveChangesAsync();

        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.ServiceId = service.ServiceId;
            a.EmployeeId = employee.EmployeeId;
            a.RoomId = room.RoomId;
            a.AppointmentStatusId = status.AppointmentStatusId;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var updateDto = new UpdateAppointmentDto
        {
            StartTime = DateTime.UtcNow.AddDays(2),
            Notes = "Updated notes"
        };

        // Act
        var result = await _controller.UpdateAppointment(appointment.AppointmentId, updateDto);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<bool>;
        response.Should().NotBeNull();
        response!.Success.Should().BeTrue();

        var updatedAppointment = await _context.Appointments.FindAsync(appointment.AppointmentId);
        updatedAppointment.Should().NotBeNull();
        updatedAppointment!.PatientNotes.Should().Be("Updated notes");
    }

    [Fact]
    public async Task UpdateAppointment_ReturnsNotFound_WhenAppointmentDoesNotExist()
    {
        // Arrange
        var updateDto = new UpdateAppointmentDto { StartTime = DateTime.UtcNow.AddDays(1) };

        // Act
        var result = await _controller.UpdateAppointment(999, updateDto);

        // Assert
        result.Should().BeOfType<NotFoundObjectResult>();
        var notFound = result as NotFoundObjectResult;
        var response = notFound!.Value as ApiResponse<AppointmentDto>;
        response.Should().NotBeNull();
        response!.Success.Should().BeFalse();
    }

    [Fact]
    public async Task UpdateAppointment_UpdatesEndTime_WhenStartTimeIsChanged()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService(s => s.Duration = 60);
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var status = TestDataBuilder.CreateAppointmentStatus();

        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.AppointmentStatuses.Add(status);
        await _context.SaveChangesAsync();

        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.ServiceId = service.ServiceId;
            a.EmployeeId = employee.EmployeeId;
            a.RoomId = room.RoomId;
            a.AppointmentStatusId = status.AppointmentStatusId;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var newStartTime = DateTime.UtcNow.AddDays(2);
        var updateDto = new UpdateAppointmentDto { StartTime = newStartTime };

        // Act
        var result = await _controller.UpdateAppointment(appointment.AppointmentId, updateDto);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var updatedAppointment = await _context.Appointments.FindAsync(appointment.AppointmentId);
        updatedAppointment!.StartTime.Should().Be(newStartTime);
        updatedAppointment.EndTime.Should().Be(newStartTime.AddMinutes(60));
    }

    [Fact]
    public async Task UpdateAppointment_ReturnsStatusCode500_WhenExceptionOccurs()
    {
        // Arrange
        _context.Dispose(); // Dispose to cause exception
        var updateDto = new UpdateAppointmentDto { StartTime = DateTime.UtcNow.AddDays(1) };

        // Act
        var result = await _controller.UpdateAppointment(1, updateDto);

        // Assert
        result.Should().BeOfType<ObjectResult>();
        var objectResult = result as ObjectResult;
        objectResult!.StatusCode.Should().Be(500);
    }

    #endregion

    #region CancelAppointment Tests

    [Fact]
    public async Task CancelAppointment_ReturnsOk_WhenCancellationIsSuccessful()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var employee = TestDataBuilder.CreateEmployee();
        var room = TestDataBuilder.CreateRoom();
        var status = TestDataBuilder.CreateAppointmentStatus();

        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.Employees.Add(employee);
        _context.Rooms.Add(room);
        _context.AppointmentStatuses.Add(status);
        await _context.SaveChangesAsync();

        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.ServiceId = service.ServiceId;
            a.EmployeeId = employee.EmployeeId;
            a.RoomId = room.RoomId;
            a.AppointmentStatusId = status.AppointmentStatusId;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.CancelAppointment(appointment.AppointmentId);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<bool>;
        response.Should().NotBeNull();
        response!.Success.Should().BeTrue();
        response.Message.Should().Be("Appointment cancelled");

        var cancelledAppointment = await _context.Appointments.FindAsync(appointment.AppointmentId);
        cancelledAppointment.Should().NotBeNull();
        cancelledAppointment!.AppointmentStatusId.Should().Be(4); // Cancelled status
    }

    [Fact]
    public async Task CancelAppointment_ReturnsNotFound_WhenAppointmentDoesNotExist()
    {
        // Act
        var result = await _controller.CancelAppointment(999);

        // Assert
        result.Should().BeOfType<NotFoundObjectResult>();
        var notFound = result as NotFoundObjectResult;
        var response = notFound!.Value as ApiResponse<bool>;
        response.Should().NotBeNull();
        response!.Success.Should().BeFalse();
    }

    [Fact]
    public async Task CancelAppointment_ReturnsStatusCode500_WhenExceptionOccurs()
    {
        // Arrange
        _context.Dispose(); // Dispose to cause exception

        // Act
        var result = await _controller.CancelAppointment(1);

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

