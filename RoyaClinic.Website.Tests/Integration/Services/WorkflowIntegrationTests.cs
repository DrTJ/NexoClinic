using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;
using AppointmentStatus = RoyaClinic.Website.Controllers.AppointmentStatus;

namespace RoyaClinic.Website.Tests.Integration.Services;

/// <summary>
/// Integration tests for the critical Appointment → Visit → Bill workflow
/// Tests the complete end-to-end workflow using in-memory database
/// </summary>
public class WorkflowIntegrationTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly WorkflowService _workflowService;
    private readonly VisitService _visitService;
    private readonly BillingService _billingService;
    private readonly AuditService _auditService;
    private readonly Patient _testPatient;
    private readonly Employee _testEmployee;
    private readonly Service _testService;
    private readonly Room _testRoom;

    public WorkflowIntegrationTests()
    {
        // Create in-memory database with seeded data
        _context = DbContextFactory.CreateSeededContext();

        // Setup AuditService with mock HttpContextAccessor
        var httpContextAccessor = new Mock<IHttpContextAccessor>();
        var httpContext = new Mock<HttpContext>();
        var user = new System.Security.Claims.ClaimsPrincipal(
            new System.Security.Claims.ClaimsIdentity(
                new[] { new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, "1") },
                "Test"));
        httpContext.Setup(c => c.User).Returns(user);
        httpContextAccessor.Setup(a => a.HttpContext).Returns(httpContext.Object);

        var logger = new Mock<ILogger<AuditService>>();
        _auditService = new AuditService(_context, httpContextAccessor.Object);

        var billingLogger = new Mock<ILogger<BillingService>>();
        _billingService = new BillingService(_context, billingLogger.Object, _auditService);

        _visitService = new VisitService(_context);

        _workflowService = new WorkflowService(_context, _visitService, _billingService);

        // Create test entities
        _testPatient = TestDataBuilder.CreatePatient(p =>
        {
            p.PatientId = 1;
            p.FirstName = "Test";
            p.LastName = "Patient";
            p.InsuranceId = 1;
        });
        _context.Patients.Add(_testPatient);

        _testEmployee = TestDataBuilder.CreateEmployee(e =>
        {
            e.EmployeeId = 1;
            e.FirstName = "Test";
            e.LastName = "Doctor";
        });
        _context.Employees.Add(_testEmployee);

        _testService = TestDataBuilder.CreateService(s =>
        {
            s.ServiceId = 1;
            s.Price = 200000m;
        });
        _context.Services.Add(_testService);

        _testRoom = TestDataBuilder.CreateRoom(r =>
        {
            r.RoomId = 1;
            r.ClinicBranchId = 1;
        });
        _context.Rooms.Add(_testRoom);

        _context.SaveChanges();
    }

    [Fact]
    public async Task CompleteWorkflow_AppointmentToVisitToBill_Success()
    {
        // Arrange: Create a completed appointment
        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = _testPatient.PatientId;
            a.EmployeeId = _testEmployee.EmployeeId;
            a.ServiceId = _testService.ServiceId;
            a.RoomId = _testRoom.RoomId;
            a.AppointmentStatusId = AppointmentStatus.Completed_2; // Completed
            a.StartTime = DateTime.UtcNow.AddDays(-1);
            a.EndTime = DateTime.UtcNow.AddDays(-1).AddHours(1);
        });

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act 1: Convert appointment to visit
        var visitResult = await _workflowService.ConvertAppointmentToVisit(appointment.AppointmentId, 1);

        // Assert 1: Visit should be created successfully
        visitResult.IsSuccess.Should().BeTrue();
        visitResult.Data.Should().NotBeNull();
        visitResult.Data!.VisitId.Should().BeGreaterThan(0);
        visitResult.Data.AppointmentId.Should().Be(appointment.AppointmentId);
        visitResult.Data.PatientId.Should().Be(_testPatient.PatientId);

        // Verify visit exists in database
        var visit = await _context.Visits
            .Include(v => v.PatientVisitServices)
            .FirstOrDefaultAsync(v => v.VisitId == visitResult.Data.VisitId);
        visit.Should().NotBeNull();
        visit!.AppointmentId.Should().Be(appointment.AppointmentId);
        visit.PatientId.Should().Be(_testPatient.PatientId);
        visit.PatientVisitServices.Should().NotBeEmpty();

        // Act 2: Mark visit as completed and add services
        visit.VisitStatus = "Completed";
        await _context.SaveChangesAsync();

        // Act 3: Generate bill from visit
        var billResult = await _workflowService.GenerateBillFromVisit(visit.VisitId, 1);

        // Assert 3: Bill should be created successfully
        billResult.IsSuccess.Should().BeTrue();
        billResult.Data.Should().NotBeNull();
        billResult.Data!.BillId.Should().BeGreaterThan(0);
        billResult.Data.VisitId.Should().Be(visit.VisitId);
        billResult.Data.TotalCost.Should().BeGreaterThan(0);

        // Verify bill exists in database
        var bill = await _context.Bills
            .FirstOrDefaultAsync(b => b.Id == billResult.Data.BillId);
        bill.Should().NotBeNull();
        bill!.VisitId.Should().Be(visit.VisitId);
        bill.PatientId.Should().Be(_testPatient.PatientId);
        bill.TotalCost.Should().BeGreaterThan(0);
        bill.WorkflowSource.Should().Be("Visit");
    }

    [Fact]
    public async Task Workflow_AppointmentToBillDirectly_Success()
    {
        // Arrange: Create a completed appointment
        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = _testPatient.PatientId;
            a.EmployeeId = _testEmployee.EmployeeId;
            a.ServiceId = _testService.ServiceId;
            a.RoomId = _testRoom.RoomId;
            a.AppointmentStatusId = AppointmentStatus.Completed_2; // Completed
            a.StartTime = DateTime.UtcNow.AddDays(-1);
            a.EndTime = DateTime.UtcNow.AddDays(-1).AddHours(1);
        });

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act: Generate bill directly from appointment
        var billResult = await _workflowService.GenerateBillFromAppointment(appointment.AppointmentId, 1);

        // Assert: Bill should be created successfully
        billResult.IsSuccess.Should().BeTrue();
        billResult.Data.Should().NotBeNull();
        billResult.Data!.BillId.Should().BeGreaterThan(0);
        billResult.Data.AppointmentId.Should().Be(appointment.AppointmentId);
        billResult.Data.TotalCost.Should().Be(_testService.Price);

        // Verify bill exists in database
        var bill = await _context.Bills
            .FirstOrDefaultAsync(b => b.Id == billResult.Data.BillId);
        bill.Should().NotBeNull();
        bill!.AppointmentId.Should().Be(appointment.AppointmentId);
        bill.PatientId.Should().Be(_testPatient.PatientId);
        bill.WorkflowSource.Should().Be("Appointment");
    }

    [Fact]
    public async Task Workflow_ConvertAppointmentToVisit_WhenAppointmentNotCompleted_ShouldFail()
    {
        // Arrange: Create a scheduled (not completed) appointment
        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = _testPatient.PatientId;
            a.EmployeeId = _testEmployee.EmployeeId;
            a.ServiceId = _testService.ServiceId;
            a.RoomId = _testRoom.RoomId;
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3; // Scheduled, not completed
            a.StartTime = DateTime.UtcNow.AddDays(1);
            a.EndTime = DateTime.UtcNow.AddDays(1).AddHours(1);
        });

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act: Try to convert appointment to visit
        var result = await _workflowService.ConvertAppointmentToVisit(appointment.AppointmentId, 1);

        // Assert: Should fail with validation error
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("تکمیل شده");
    }

    [Fact]
    public async Task Workflow_ConvertAppointmentToVisit_WhenVisitAlreadyExists_ShouldFail()
    {
        // Arrange: Create a completed appointment with existing visit
        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = _testPatient.PatientId;
            a.EmployeeId = _testEmployee.EmployeeId;
            a.ServiceId = _testService.ServiceId;
            a.RoomId = _testRoom.RoomId;
            a.AppointmentStatusId = AppointmentStatus.Completed_2;
            a.StartTime = DateTime.UtcNow.AddDays(-1);
            a.EndTime = DateTime.UtcNow.AddDays(-1).AddHours(1);
        });

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Create visit for this appointment
        var existingVisit = TestDataBuilder.CreateVisit(v =>
        {
            v.AppointmentId = appointment.AppointmentId;
            v.PatientId = _testPatient.PatientId;
            v.MainPractitionerId = _testEmployee.EmployeeId;
        });
        _context.Visits.Add(existingVisit);
        await _context.SaveChangesAsync();

        // Act: Try to convert appointment to visit again
        var result = await _workflowService.ConvertAppointmentToVisit(appointment.AppointmentId, 1);

        // Assert: Should fail with error about existing visit
        result.IsSuccess.Should().BeFalse();
        result.ErrorMessage.Should().Contain("ویزیت");
    }

    [Fact]
    public async Task Workflow_GenerateBillFromVisit_WhenVisitNotCompleted_ShouldFail()
    {
        // Arrange: Create a completed appointment and visit
        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = _testPatient.PatientId;
            a.EmployeeId = _testEmployee.EmployeeId;
            a.ServiceId = _testService.ServiceId;
            a.RoomId = _testRoom.RoomId;
            a.AppointmentStatusId = AppointmentStatus.Completed_2;
            a.StartTime = DateTime.UtcNow.AddDays(-1);
            a.EndTime = DateTime.UtcNow.AddDays(-1).AddHours(1);
        });

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var visitResult = await _workflowService.ConvertAppointmentToVisit(appointment.AppointmentId, 1);
        var visit = await _context.Visits.FindAsync(visitResult.Data!.VisitId);
        visit!.VisitStatus = "Scheduled"; // Not completed

        // Act: Try to generate bill from incomplete visit
        var billResult = await _workflowService.GenerateBillFromVisit(visit.VisitId, 1);

        // Assert: Should fail
        billResult.IsSuccess.Should().BeFalse();
        billResult.ErrorMessage.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Workflow_GenerateBillFromVisit_WhenBillAlreadyExists_ShouldFail()
    {
        // Arrange: Create a completed appointment, visit, and bill
        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = _testPatient.PatientId;
            a.EmployeeId = _testEmployee.EmployeeId;
            a.ServiceId = _testService.ServiceId;
            a.RoomId = _testRoom.RoomId;
            a.AppointmentStatusId = AppointmentStatus.Completed_2;
            a.StartTime = DateTime.UtcNow.AddDays(-1);
            a.EndTime = DateTime.UtcNow.AddDays(-1).AddHours(1);
        });

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var visitResult = await _workflowService.ConvertAppointmentToVisit(appointment.AppointmentId, 1);
        var visit = await _context.Visits.FindAsync(visitResult.Data!.VisitId);
        visit!.VisitStatus = "Completed";
        await _context.SaveChangesAsync();

        // Create existing bill
        var existingBill = TestDataBuilder.CreateBill(b =>
        {
            b.VisitId = visit.VisitId;
            b.PatientId = _testPatient.PatientId;
        });
        _context.Bills.Add(existingBill);
        await _context.SaveChangesAsync();

        // Act: Try to generate bill again
        var billResult = await _workflowService.GenerateBillFromVisit(visit.VisitId, 1);

        // Assert: Should fail with error about existing bill
        billResult.IsSuccess.Should().BeFalse();
        billResult.ErrorMessage.Should().Contain("فاکتور");
    }

    [Fact]
    public async Task Workflow_GetAppointmentWorkflowStatus_ReturnsCompleteStatus()
    {
        // Arrange: Create a completed appointment with visit and bill
        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = _testPatient.PatientId;
            a.EmployeeId = _testEmployee.EmployeeId;
            a.ServiceId = _testService.ServiceId;
            a.RoomId = _testRoom.RoomId;
            a.AppointmentStatusId = AppointmentStatus.Completed_2;
            a.StartTime = DateTime.UtcNow.AddDays(-1);
            a.EndTime = DateTime.UtcNow.AddDays(-1).AddHours(1);
        });

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var visitResult = await _workflowService.ConvertAppointmentToVisit(appointment.AppointmentId, 1);
        var visit = await _context.Visits.FindAsync(visitResult.Data!.VisitId);
        visit!.VisitStatus = "Completed";
        await _context.SaveChangesAsync();

        var billResult = await _workflowService.GenerateBillFromVisit(visit.VisitId, 1);

        // Act: Get workflow status
        var status = await _workflowService.GetAppointmentWorkflowStatus(appointment.AppointmentId);

        // Assert: Status should reflect complete workflow
        status.Should().NotBeNull();
        status.AppointmentId.Should().Be(appointment.AppointmentId);
        status.HasVisit.Should().BeTrue();
        status.VisitId.Should().Be(visit.VisitId);
        status.HasBill.Should().BeTrue();
        status.BillId.Should().Be(billResult.Data!.BillId);
        status.BillNumber.Should().NotBeNullOrEmpty();
    }

    public void Dispose()
    {
        _context?.Dispose();
    }
}

