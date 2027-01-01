using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;
using AppointmentStatus = RoyaClinic.Website.Controllers.AppointmentStatus;

namespace RoyaClinic.Website.Tests.Integration.Controllers;

/// <summary>
/// End-to-end integration tests that test complete workflows through controllers
/// These tests verify the entire flow from user action to database persistence
/// </summary>
public class EndToEndIntegrationTests : IDisposable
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

    public EndToEndIntegrationTests()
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
    public async Task EndToEnd_CompleteAppointmentWorkflow_Success()
    {
        // Step 1: Create an appointment
        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = _testPatient.PatientId;
            a.EmployeeId = _testEmployee.EmployeeId;
            a.ServiceId = _testService.ServiceId;
            a.RoomId = _testRoom.RoomId;
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
            a.StartTime = DateTime.UtcNow.AddDays(1);
            a.EndTime = DateTime.UtcNow.AddDays(1).AddHours(1);
        });

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var appointmentId = appointment.AppointmentId;
        appointmentId.Should().BeGreaterThan(0);

        // Step 2: Mark appointment as completed
        appointment.AppointmentStatusId = AppointmentStatus.Completed_2;
        appointment.CheckInTime = DateTime.UtcNow;
        appointment.CheckOutTime = DateTime.UtcNow.AddHours(1);
        await _context.SaveChangesAsync();

        // Verify appointment is completed
        var completedAppointment = await _context.Appointments.FindAsync(appointmentId);
        completedAppointment!.AppointmentStatusId.Should().Be(AppointmentStatus.Completed_2);

        // Step 3: Convert appointment to visit
        var visitResult = await _workflowService.ConvertAppointmentToVisit(appointmentId, 1);
        visitResult.IsSuccess.Should().BeTrue();

        var visitId = visitResult.Data!.VisitId;
        visitId.Should().BeGreaterThan(0);

        // Verify visit exists with correct data
        var visit = await _context.Visits
            .Include(v => v.PatientVisitServices)
            .ThenInclude(pvs => pvs.Service)
            .FirstOrDefaultAsync(v => v.VisitId == visitId);
        visit.Should().NotBeNull();
        visit!.AppointmentId.Should().Be(appointmentId);
        visit.PatientId.Should().Be(_testPatient.PatientId);
        visit.PatientVisitServices.Should().NotBeEmpty();
        visit.PatientVisitServices.First().ServiceId.Should().Be(_testService.ServiceId);

        // Step 4: Mark visit as completed
        visit.VisitStatus = "Completed";
        await _context.SaveChangesAsync();

        // Step 5: Generate bill from visit
        var billResult = await _workflowService.GenerateBillFromVisit(visitId, 1);
        billResult.IsSuccess.Should().BeTrue();

        var billId = billResult.Data!.BillId;
        billId.Should().BeGreaterThan(0);

        // Verify bill exists with correct data
        var bill = await _context.Bills.FindAsync(billId);
        bill.Should().NotBeNull();
        bill!.VisitId.Should().Be(visitId);
        bill.PatientId.Should().Be(_testPatient.PatientId);
        bill.TotalCost.Should().BeGreaterThan(0);
        bill.WorkflowSource.Should().Be("Visit");
        bill.BillNumber.Should().NotBeNullOrEmpty();

        // Step 6: Verify audit logs were created
        var auditLogs = await _context.AuditLogs
            .Where(a => a.EntityType == "Bill" && a.EntityId == billId.ToString())
            .ToListAsync();
        auditLogs.Should().NotBeEmpty();
        auditLogs.Should().Contain(a => a.Action == "Create");
    }

    [Fact]
    public async Task EndToEnd_AppointmentToBillDirectly_Success()
    {
        // Step 1: Create and complete an appointment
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

        // Step 2: Generate bill directly from appointment
        var billResult = await _workflowService.GenerateBillFromAppointment(appointment.AppointmentId, 1);
        billResult.IsSuccess.Should().BeTrue();

        // Step 3: Verify bill was created
        var bill = await _context.Bills
            .FirstOrDefaultAsync(b => b.AppointmentId == appointment.AppointmentId);
        bill.Should().NotBeNull();
        bill!.WorkflowSource.Should().Be("Appointment");
        bill.TotalCost.Should().Be(_testService.Price);
    }

    [Fact]
    public async Task EndToEnd_WorkflowStatusTracking_Success()
    {
        // Step 1: Create appointment
        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = _testPatient.PatientId;
            a.EmployeeId = _testEmployee.EmployeeId;
            a.ServiceId = _testService.ServiceId;
            a.RoomId = _testRoom.RoomId;
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
            a.StartTime = DateTime.UtcNow.AddDays(1);
            a.EndTime = DateTime.UtcNow.AddDays(1).AddHours(1);
        });

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Step 2: Check initial workflow status
        var initialStatus = await _workflowService.GetAppointmentWorkflowStatus(appointment.AppointmentId);
        initialStatus.HasVisit.Should().BeFalse();
        initialStatus.HasBill.Should().BeFalse();

        // Step 3: Complete appointment and create visit
        appointment.AppointmentStatusId = AppointmentStatus.Completed_2;
        await _context.SaveChangesAsync();

        var visitResult = await _workflowService.ConvertAppointmentToVisit(appointment.AppointmentId, 1);
        visitResult.IsSuccess.Should().BeTrue();

        // Step 4: Check workflow status after visit creation
        var afterVisitStatus = await _workflowService.GetAppointmentWorkflowStatus(appointment.AppointmentId);
        afterVisitStatus.HasVisit.Should().BeTrue();
        afterVisitStatus.VisitId.Should().Be(visitResult.Data!.VisitId);
        afterVisitStatus.HasBill.Should().BeFalse();

        // Step 5: Complete visit and create bill
        var visit = await _context.Visits.FindAsync(visitResult.Data.VisitId);
        visit!.VisitStatus = "Completed";
        await _context.SaveChangesAsync();

        var billResult = await _workflowService.GenerateBillFromVisit(visit.VisitId, 1);
        billResult.IsSuccess.Should().BeTrue();

        // Step 6: Check final workflow status
        var finalStatus = await _workflowService.GetAppointmentWorkflowStatus(appointment.AppointmentId);
        finalStatus.HasVisit.Should().BeTrue();
        finalStatus.HasBill.Should().BeTrue();
        finalStatus.BillId.Should().Be(billResult.Data!.BillId);
        finalStatus.BillNumber.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task EndToEnd_WorkflowActions_ReflectCorrectState()
    {
        // Step 1: Create scheduled appointment
        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = _testPatient.PatientId;
            a.EmployeeId = _testEmployee.EmployeeId;
            a.ServiceId = _testService.ServiceId;
            a.RoomId = _testRoom.RoomId;
            a.AppointmentStatusId = AppointmentStatus.Scheduled_3;
            a.StartTime = DateTime.UtcNow.AddDays(1);
            a.EndTime = DateTime.UtcNow.AddDays(1).AddHours(1);
        });

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Step 2: Check workflow actions for scheduled appointment
        var scheduledActions = await _workflowService.GetAppointmentWorkflowActions(appointment.AppointmentId);
        scheduledActions.CanCreateVisit.Should().BeFalse(); // Not completed yet
        scheduledActions.CanGenerateBill.Should().BeFalse(); // Not completed yet

        // Step 3: Complete appointment
        appointment.AppointmentStatusId = AppointmentStatus.Completed_2;
        await _context.SaveChangesAsync();

        // Step 4: Check workflow actions for completed appointment
        var completedActions = await _workflowService.GetAppointmentWorkflowActions(appointment.AppointmentId);
        completedActions.CanCreateVisit.Should().BeTrue();
        completedActions.CanGenerateBill.Should().BeTrue();
        completedActions.HasVisit.Should().BeFalse();
        completedActions.HasBill.Should().BeFalse();

        // Step 5: Create visit
        var visitResult = await _workflowService.ConvertAppointmentToVisit(appointment.AppointmentId, 1);
        visitResult.IsSuccess.Should().BeTrue();

        // Step 6: Check workflow actions after visit creation
        var afterVisitActions = await _workflowService.GetAppointmentWorkflowActions(appointment.AppointmentId);
        afterVisitActions.HasVisit.Should().BeTrue();
        afterVisitActions.VisitId.Should().Be(visitResult.Data!.VisitId);
        afterVisitActions.CanCreateVisit.Should().BeFalse(); // Visit already exists
    }

    [Fact]
    public async Task EndToEnd_DataIntegrity_Maintained()
    {
        // This test verifies that data integrity is maintained throughout the workflow

        // Step 1: Create appointment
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

        var originalAppointmentId = appointment.AppointmentId;

        // Step 2: Create visit
        var visitResult = await _workflowService.ConvertAppointmentToVisit(appointment.AppointmentId, 1);
        var visitId = visitResult.Data!.VisitId;

        // Step 3: Verify relationships
        var visit = await _context.Visits
            .Include(v => v.Appointment)
            .FirstOrDefaultAsync(v => v.VisitId == visitId);
        visit!.Appointment.Should().NotBeNull();
        visit.Appointment!.AppointmentId.Should().Be(originalAppointmentId);

        // Step 4: Create bill
        visit.VisitStatus = "Completed";
        await _context.SaveChangesAsync();

        var billResult = await _workflowService.GenerateBillFromVisit(visitId, 1);
        var billId = billResult.Data!.BillId;

        // Step 5: Verify all relationships are correct
        var bill = await _context.Bills
            .Include(b => b.Visit)
            .Include(b => b.Patient)
            .FirstOrDefaultAsync(b => b.Id == billId);

        bill!.Visit.Should().NotBeNull();
        bill.Visit!.VisitId.Should().Be(visitId);
        bill.Patient.Should().NotBeNull();
        bill.Patient!.PatientId.Should().Be(_testPatient.PatientId);

        // Step 6: Verify appointment still exists and is linked
        var finalAppointment = await _context.Appointments
            .Include(a => a.Visit)
            .FirstOrDefaultAsync(a => a.AppointmentId == originalAppointmentId);
        finalAppointment!.Visit.Should().NotBeNull();
        finalAppointment.Visit!.VisitId.Should().Be(visitId);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }
}

