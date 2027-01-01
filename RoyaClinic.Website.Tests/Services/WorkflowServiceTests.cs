using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Services;

public class WorkflowServiceTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<VisitService> _mockVisitService;
    private readonly Mock<BillingService> _mockBillingService;
    private readonly WorkflowService _service;

    public WorkflowServiceTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockVisitService = new Mock<VisitService>(_context);
        _mockBillingService = new Mock<BillingService>(_context);
        _service = new WorkflowService(_context, _mockVisitService.Object, _mockBillingService.Object);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region ConvertAppointmentToVisit Tests

    [Fact]
    public async Task ConvertAppointmentToVisit_ReturnsSuccess_WhenAppointmentIsValid()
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
            a.AppointmentStatusId = AppointmentStatus.Completed_2;
            a.Visit = null;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var visit = TestDataBuilder.CreateVisit(v =>
        {
            v.VisitId = 100;
            v.PatientId = patient.PatientId;
            v.AppointmentId = appointment.AppointmentId;
        });

        _mockVisitService
            .Setup(s => s.CreateVisitFromAppointment(appointment.AppointmentId, It.IsAny<long>()))
            .ReturnsAsync(visit);

        // Act
        var result = await _service.ConvertAppointmentToVisit(appointment.AppointmentId, 1);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.VisitId.Should().Be(visit.VisitId);
        result.Data.AppointmentId.Should().Be(appointment.AppointmentId);
        result.Data.PatientId.Should().Be(patient.PatientId);
        result.Message.Should().Contain("ویزیت");
        _mockVisitService.Verify(s => s.CreateVisitFromAppointment(appointment.AppointmentId, It.IsAny<long>()), Times.Once);
    }

    [Fact]
    public async Task ConvertAppointmentToVisit_ReturnsFailure_WhenAppointmentNotFound()
    {
        // Arrange
        var nonExistentAppointmentId = 99999L;

        // Act
        var result = await _service.ConvertAppointmentToVisit(nonExistentAppointmentId, 1);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("نوبت یافت نشد");
        result.Data.Should().BeNull();
        _mockVisitService.Verify(s => s.CreateVisitFromAppointment(It.IsAny<long>(), It.IsAny<long>()), Times.Never);
    }

    [Fact]
    public async Task ConvertAppointmentToVisit_ReturnsFailure_WhenAppointmentNotCompleted()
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
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3; // Not completed
            a.Visit = null;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ConvertAppointmentToVisit(appointment.AppointmentId, 1);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("فقط نوبت‌های تکمیل شده");
        result.Data.Should().BeNull();
        _mockVisitService.Verify(s => s.CreateVisitFromAppointment(It.IsAny<long>(), It.IsAny<long>()), Times.Never);
    }

    [Fact]
    public async Task ConvertAppointmentToVisit_ReturnsFailure_WhenVisitAlreadyExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var existingVisit = TestDataBuilder.CreateVisit();
        _context.Visits.Add(existingVisit);
        await _context.SaveChangesAsync();

        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.AppointmentStatusId = AppointmentStatus.Completed_2;
            a.Visit = existingVisit;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ConvertAppointmentToVisit(appointment.AppointmentId, 1);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("ویزیت قبلاً");
        result.Data.Should().BeNull();
        _mockVisitService.Verify(s => s.CreateVisitFromAppointment(It.IsAny<long>(), It.IsAny<long>()), Times.Never);
    }

    [Fact]
    public async Task ConvertAppointmentToVisit_ReturnsFailure_WhenVisitServiceThrowsException()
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
            a.AppointmentStatusId = AppointmentStatus.Completed_2;
            a.Visit = null;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        _mockVisitService
            .Setup(s => s.CreateVisitFromAppointment(appointment.AppointmentId, It.IsAny<long>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        var result = await _service.ConvertAppointmentToVisit(appointment.AppointmentId, 1);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("خطا در ایجاد ویزیت");
        result.Data.Should().BeNull();
    }

    #endregion

    #region GenerateBillFromAppointment Tests

    [Fact]
    public async Task GenerateBillFromAppointment_ReturnsSuccess_WhenAppointmentIsValid()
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
            a.AppointmentStatusId = AppointmentStatus.Completed_2;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var bill = TestDataBuilder.CreateBill(b =>
        {
            b.Id = 100;
            b.BillNumber = "BILL-0100";
            b.AppointmentId = appointment.AppointmentId;
            b.PatientId = patient.PatientId;
            b.TotalCost = 150000m;
        });

        _mockBillingService
            .Setup(s => s.GenerateBillFromAppointment(appointment.AppointmentId, It.IsAny<long>()))
            .ReturnsAsync(bill);

        // Act
        var result = await _service.GenerateBillFromAppointment(appointment.AppointmentId, 1);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.BillId.Should().Be(bill.Id);
        result.Data.BillNumber.Should().Be(bill.BillNumber);
        result.Data.AppointmentId.Should().Be(appointment.AppointmentId);
        result.Data.TotalCost.Should().Be(bill.TotalCost);
        result.Message.Should().Contain("فاکتور");
        _mockBillingService.Verify(s => s.GenerateBillFromAppointment(appointment.AppointmentId, It.IsAny<long>()), Times.Once);
    }

    [Fact]
    public async Task GenerateBillFromAppointment_ReturnsFailure_WhenAppointmentNotFound()
    {
        // Arrange
        var nonExistentAppointmentId = 99999L;

        // Act
        var result = await _service.GenerateBillFromAppointment(nonExistentAppointmentId, 1);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("نوبت یافت نشد");
        result.Data.Should().BeNull();
        _mockBillingService.Verify(s => s.GenerateBillFromAppointment(It.IsAny<long>(), It.IsAny<long>()), Times.Never);
    }

    [Fact]
    public async Task GenerateBillFromAppointment_ReturnsFailure_WhenBillingServiceThrowsException()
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
            a.AppointmentStatusId = AppointmentStatus.Completed_2;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        _mockBillingService
            .Setup(s => s.GenerateBillFromAppointment(appointment.AppointmentId, It.IsAny<long>()))
            .ThrowsAsync(new Exception("Billing error"));

        // Act
        var result = await _service.GenerateBillFromAppointment(appointment.AppointmentId, 1);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("خطا در ایجاد فاکتور");
        result.Data.Should().BeNull();
    }

    #endregion

    #region GenerateBillFromVisit Tests

    [Fact]
    public async Task GenerateBillFromVisit_ReturnsSuccess_WhenVisitIsValid()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var visit = TestDataBuilder.CreateVisit(v => v.PatientId = patient.PatientId);
        
        _context.Patients.Add(patient);
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        var bill = TestDataBuilder.CreateBill(b =>
        {
            b.Id = 100;
            b.BillNumber = "BILL-0100";
            b.VisitId = visit.VisitId;
            b.PatientId = patient.PatientId;
            b.TotalCost = 200000m;
        });

        _mockBillingService
            .Setup(s => s.GenerateBillFromVisit(visit.VisitId, It.IsAny<long>()))
            .ReturnsAsync(bill);

        // Act
        var result = await _service.GenerateBillFromVisit(visit.VisitId, 1);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.BillId.Should().Be(bill.Id);
        result.Data.BillNumber.Should().Be(bill.BillNumber);
        result.Data.VisitId.Should().Be(visit.VisitId);
        result.Data.TotalCost.Should().Be(bill.TotalCost);
        result.Message.Should().Contain("فاکتور");
        _mockBillingService.Verify(s => s.GenerateBillFromVisit(visit.VisitId, It.IsAny<long>()), Times.Once);
    }

    [Fact]
    public async Task GenerateBillFromVisit_ReturnsFailure_WhenBillAlreadyExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var visit = TestDataBuilder.CreateVisit(v => v.PatientId = patient.PatientId);
        var existingBill = TestDataBuilder.CreateBill(b =>
        {
            b.VisitId = visit.VisitId;
            b.PatientId = patient.PatientId;
            b.BillNumber = "BILL-EXISTING";
        });
        
        _context.Patients.Add(patient);
        _context.Visits.Add(visit);
        _context.Bills.Add(existingBill);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GenerateBillFromVisit(visit.VisitId, 1);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("فاکتور");
        result.ErrorMessage.Should().Contain("قبلاً");
        result.Data.Should().BeNull();
        _mockBillingService.Verify(s => s.GenerateBillFromVisit(It.IsAny<long>(), It.IsAny<long>()), Times.Never);
    }

    [Fact]
    public async Task GenerateBillFromVisit_ReturnsFailure_WhenBillingServiceThrowsException()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var visit = TestDataBuilder.CreateVisit(v => v.PatientId = patient.PatientId);
        
        _context.Patients.Add(patient);
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        _mockBillingService
            .Setup(s => s.GenerateBillFromVisit(visit.VisitId, It.IsAny<long>()))
            .ThrowsAsync(new Exception("Billing error"));

        // Act
        var result = await _service.GenerateBillFromVisit(visit.VisitId, 1);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("خطا در ایجاد فاکتور");
        result.Data.Should().BeNull();
    }

    #endregion

    #region ValidateAppointmentForVisit Tests

    [Fact]
    public async Task ValidateAppointmentForVisit_ReturnsValid_WhenAppointmentIsCompleted()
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
            a.AppointmentStatusId = AppointmentStatus.Completed_2;
            a.Visit = null;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ValidateAppointmentForVisit(appointment.AppointmentId);

        // Assert
        result.IsValid.Should().BeTrue();
        result.ErrorMessage.Should().BeEmpty();
    }

    [Fact]
    public async Task ValidateAppointmentForVisit_ReturnsInvalid_WhenAppointmentNotFound()
    {
        // Arrange
        var nonExistentAppointmentId = 99999L;

        // Act
        var result = await _service.ValidateAppointmentForVisit(nonExistentAppointmentId);

        // Assert
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("نوبت یافت نشد");
    }

    [Fact]
    public async Task ValidateAppointmentForVisit_ReturnsInvalid_WhenAppointmentNotCompleted()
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
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3; // Not completed
            a.Visit = null;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ValidateAppointmentForVisit(appointment.AppointmentId);

        // Assert
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("فقط نوبت‌های تکمیل شده");
    }

    [Fact]
    public async Task ValidateAppointmentForVisit_ReturnsInvalid_WhenVisitAlreadyExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var existingVisit = TestDataBuilder.CreateVisit();
        _context.Visits.Add(existingVisit);
        await _context.SaveChangesAsync();

        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.AppointmentStatusId = AppointmentStatus.Completed_2;
            a.Visit = existingVisit;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ValidateAppointmentForVisit(appointment.AppointmentId);

        // Assert
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("ویزیت قبلاً");
    }

    #endregion

    #region ValidateVisitForBill Tests

    [Fact]
    public async Task ValidateVisitForBill_ReturnsValid_WhenVisitHasServices()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var visit = TestDataBuilder.CreateVisit(v => v.PatientId = patient.PatientId);
        
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        var patientVisitService = new PatientVisitService
        {
            PatientVisitServiceId = 1,
            VisitId = visit.VisitId,
            ServiceId = service.ServiceId,
            Service = service,
            Quantity = 1,
            UnitPrice = service.Price,
            TotalPrice = service.Price,
            Notes = "Test service"
        };
        _context.PatientVisitServices.Add(patientVisitService);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ValidateVisitForBill(visit.VisitId);

        // Assert
        result.IsValid.Should().BeTrue();
        result.ErrorMessage.Should().BeEmpty();
    }

    [Fact]
    public async Task ValidateVisitForBill_ReturnsInvalid_WhenVisitNotFound()
    {
        // Arrange
        var nonExistentVisitId = 99999L;

        // Act
        var result = await _service.ValidateVisitForBill(nonExistentVisitId);

        // Assert
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("ویزیت یافت نشد");
    }

    [Fact]
    public async Task ValidateVisitForBill_ReturnsInvalid_WhenVisitHasNoServices()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var visit = TestDataBuilder.CreateVisit(v => v.PatientId = patient.PatientId);
        
        _context.Patients.Add(patient);
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ValidateVisitForBill(visit.VisitId);

        // Assert
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("هیچ خدمتی");
    }

    [Fact]
    public async Task ValidateVisitForBill_ReturnsInvalid_WhenBillAlreadyExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var visit = TestDataBuilder.CreateVisit(v => v.PatientId = patient.PatientId);
        
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        var patientVisitService = new PatientVisitService
        {
            PatientVisitServiceId = 1,
            VisitId = visit.VisitId,
            ServiceId = service.ServiceId,
            Service = service,
            Quantity = 1,
            UnitPrice = service.Price,
            TotalPrice = service.Price
        };
        _context.PatientVisitServices.Add(patientVisitService);

        var existingBill = TestDataBuilder.CreateBill(b =>
        {
            b.VisitId = visit.VisitId;
            b.PatientId = patient.PatientId;
        });
        _context.Bills.Add(existingBill);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ValidateVisitForBill(visit.VisitId);

        // Assert
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("فاکتور قبلاً");
    }

    #endregion

    #region GetAppointmentWorkflowActions Tests

    [Fact]
    public async Task GetAppointmentWorkflowActions_ReturnsActions_WhenAppointmentExists()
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
            a.AppointmentStatusId = AppointmentStatus.Completed_2;
            a.Visit = null;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAppointmentWorkflowActions(appointment.AppointmentId);

        // Assert
        result.Should().NotBeNull();
        result.AppointmentId.Should().Be(appointment.AppointmentId);
        result.CanCreateVisit.Should().BeTrue();
        result.CanGenerateBill.Should().BeTrue();
        result.HasVisit.Should().BeFalse();
    }

    [Fact]
    public async Task GetAppointmentWorkflowActions_ReturnsActions_WhenAppointmentHasVisit()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var visit = TestDataBuilder.CreateVisit();
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.AppointmentStatusId = AppointmentStatus.Completed_2;
            a.Visit = visit;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAppointmentWorkflowActions(appointment.AppointmentId);

        // Assert
        result.Should().NotBeNull();
        result.AppointmentId.Should().Be(appointment.AppointmentId);
        result.CanCreateVisit.Should().BeFalse();
        result.HasVisit.Should().BeTrue();
    }

    [Fact]
    public async Task GetAppointmentWorkflowActions_ReturnsActions_WhenAppointmentNotFound()
    {
        // Arrange
        var nonExistentAppointmentId = 99999L;

        // Act
        var result = await _service.GetAppointmentWorkflowActions(nonExistentAppointmentId);

        // Assert
        result.Should().NotBeNull();
        result.AppointmentId.Should().Be(nonExistentAppointmentId);
        result.CanCreateVisit.Should().BeFalse();
        result.CanGenerateBill.Should().BeFalse();
    }

    [Fact]
    public async Task GetAppointmentWorkflowActions_ReturnsActions_WhenAppointmentNotCompleted()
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
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3; // Not completed
            a.Visit = null;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAppointmentWorkflowActions(appointment.AppointmentId);

        // Assert
        result.Should().NotBeNull();
        result.AppointmentId.Should().Be(appointment.AppointmentId);
        result.CanCreateVisit.Should().BeFalse();
        result.CanGenerateBill.Should().BeFalse();
    }

    #endregion

    #region GetVisitWorkflowActions Tests

    [Fact]
    public async Task GetVisitWorkflowActions_ReturnsActions_WhenVisitHasServices()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var visit = TestDataBuilder.CreateVisit(v => v.PatientId = patient.PatientId);
        
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        var patientVisitService = new PatientVisitService
        {
            PatientVisitServiceId = 1,
            VisitId = visit.VisitId,
            ServiceId = service.ServiceId,
            Service = service,
            Quantity = 1,
            UnitPrice = service.Price,
            TotalPrice = service.Price
        };
        _context.PatientVisitServices.Add(patientVisitService);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetVisitWorkflowActions(visit.VisitId);

        // Assert
        result.Should().NotBeNull();
        result.VisitId.Should().Be(visit.VisitId);
        result.HasServices.Should().BeTrue();
        result.CanGenerateBill.Should().BeTrue();
        result.HasBill.Should().BeFalse();
    }

    [Fact]
    public async Task GetVisitWorkflowActions_ReturnsActions_WhenVisitHasBill()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var visit = TestDataBuilder.CreateVisit(v => v.PatientId = patient.PatientId);
        
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        var patientVisitService = new PatientVisitService
        {
            PatientVisitServiceId = 1,
            VisitId = visit.VisitId,
            ServiceId = service.ServiceId,
            Service = service,
            Quantity = 1,
            UnitPrice = service.Price,
            TotalPrice = service.Price
        };
        _context.PatientVisitServices.Add(patientVisitService);

        var bill = TestDataBuilder.CreateBill(b =>
        {
            b.VisitId = visit.VisitId;
            b.PatientId = patient.PatientId;
            b.BillNumber = "BILL-0100";
        });
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetVisitWorkflowActions(visit.VisitId);

        // Assert
        result.Should().NotBeNull();
        result.VisitId.Should().Be(visit.VisitId);
        result.HasServices.Should().BeTrue();
        result.CanGenerateBill.Should().BeFalse();
        result.HasBill.Should().BeTrue();
        result.BillId.Should().Be(bill.Id);
        result.BillNumber.Should().Be(bill.BillNumber);
    }

    [Fact]
    public async Task GetVisitWorkflowActions_ReturnsActions_WhenVisitNotFound()
    {
        // Arrange
        var nonExistentVisitId = 99999L;

        // Act
        var result = await _service.GetVisitWorkflowActions(nonExistentVisitId);

        // Assert
        result.Should().NotBeNull();
        result.VisitId.Should().Be(nonExistentVisitId);
        result.HasServices.Should().BeFalse();
        result.CanGenerateBill.Should().BeFalse();
    }

    [Fact]
    public async Task GetVisitWorkflowActions_ReturnsActions_WhenVisitHasNoServices()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var visit = TestDataBuilder.CreateVisit(v => v.PatientId = patient.PatientId);
        
        _context.Patients.Add(patient);
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetVisitWorkflowActions(visit.VisitId);

        // Assert
        result.Should().NotBeNull();
        result.VisitId.Should().Be(visit.VisitId);
        result.HasServices.Should().BeFalse();
        result.CanGenerateBill.Should().BeFalse();
    }

    #endregion

    #region GetAppointmentWorkflowStatus Tests

    [Fact]
    public async Task GetAppointmentWorkflowStatus_ReturnsStatus_WhenAppointmentExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p =>
        {
            p.FirstName = "John";
            p.LastName = "Doe";
        });
        var employee = TestDataBuilder.CreateEmployee(e =>
        {
            e.FirstName = "Dr. Jane";
            e.LastName = "Smith";
        });
        var service = TestDataBuilder.CreateService(s =>
        {
            s.Name = "Consultation";
            s.Price = 150000m;
        });
        
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.AppointmentStatusId = AppointmentStatus.Completed_2;
            a.StartTime = DateTime.UtcNow;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAppointmentWorkflowStatus(appointment.AppointmentId);

        // Assert
        result.Should().NotBeNull();
        result.AppointmentId.Should().Be(appointment.AppointmentId);
        result.AppointmentDateTime.Should().Be(appointment.StartTime);
        result.PatientName.Should().Be("John Doe");
        result.DoctorName.Should().Be("Dr. Jane Smith");
        result.ServiceName.Should().Be("Consultation");
        result.HasVisit.Should().BeFalse();
    }

    [Fact]
    public async Task GetAppointmentWorkflowStatus_ReturnsStatus_WhenAppointmentHasVisit()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService(s => s.Price = 200000m);
        
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var visit = TestDataBuilder.CreateVisit(v =>
        {
            v.PatientId = patient.PatientId;
            v.VisitId = 100;
        });
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        var visitService = new PatientVisitService
        {
            PatientVisitServiceId = 1,
            VisitId = visit.VisitId,
            ServiceId = service.ServiceId,
            Service = service,
            Quantity = 1,
            UnitPrice = service.Price,
            TotalPrice = service.Price
        };
        _context.PatientVisitServices.Add(visitService);
        await _context.SaveChangesAsync();

        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.AppointmentStatusId = AppointmentStatus.Completed_2;
            a.Visit = visit;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAppointmentWorkflowStatus(appointment.AppointmentId);

        // Assert
        result.Should().NotBeNull();
        result.AppointmentId.Should().Be(appointment.AppointmentId);
        result.HasVisit.Should().BeTrue();
        result.VisitId.Should().Be(visit.VisitId);
        result.VisitServicesCount.Should().Be(1);
        result.TotalCost.Should().Be(200000m);
    }

    [Fact]
    public async Task GetAppointmentWorkflowStatus_ReturnsStatus_WhenAppointmentHasBill()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var employee = TestDataBuilder.CreateEmployee();
        var service = TestDataBuilder.CreateService();
        
        _context.Patients.Add(patient);
        _context.Employees.Add(employee);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var visit = TestDataBuilder.CreateVisit();
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        var bill = TestDataBuilder.CreateBill(b =>
        {
            b.Id = 100;
            b.BillNumber = "BILL-0100";
            b.AppointmentId = 1;
            b.PatientId = patient.PatientId;
        });
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.AppointmentId = 1;
            a.PatientId = patient.PatientId;
            a.EmployeeId = employee.EmployeeId;
            a.ServiceId = service.ServiceId;
            a.AppointmentStatusId = AppointmentStatus.Completed_2;
            a.Visit = visit;
        });
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetAppointmentWorkflowStatus(appointment.AppointmentId);

        // Assert
        result.Should().NotBeNull();
        result.AppointmentId.Should().Be(appointment.AppointmentId);
        result.HasBill.Should().BeTrue();
        result.BillId.Should().Be(bill.Id);
        result.BillNumber.Should().Be(bill.BillNumber);
    }

    [Fact]
    public async Task GetAppointmentWorkflowStatus_ReturnsStatus_WhenAppointmentNotFound()
    {
        // Arrange
        var nonExistentAppointmentId = 99999L;

        // Act
        var result = await _service.GetAppointmentWorkflowStatus(nonExistentAppointmentId);

        // Assert
        result.Should().NotBeNull();
        result.AppointmentId.Should().Be(nonExistentAppointmentId);
        result.PatientName.Should().BeEmpty();
        result.DoctorName.Should().BeEmpty();
    }

    #endregion
}

