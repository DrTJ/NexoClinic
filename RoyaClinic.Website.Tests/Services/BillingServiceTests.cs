using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Services;

public class BillingServiceTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<ILogger<BillingService>> _mockLogger;
    private readonly Mock<AuditService> _mockAuditService;
    private readonly BillingService _service;

    public BillingServiceTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockLogger = new Mock<ILogger<BillingService>>();
        _mockAuditService = new Mock<AuditService>(_context, Mock.Of<IHttpContextAccessor>());
        _service = new BillingService(_context, _mockLogger.Object, _mockAuditService.Object);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region CalculateInsuranceCoverage Tests

    [Fact]
    public async Task CalculateInsuranceCoverage_ReturnsZero_WhenPatientHasNoInsurance()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => p.InsuranceId = null);
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.CalculateInsuranceCoverage(patient.PatientId, null, 100000m);

        // Assert
        result.Should().Be(0);
    }

    [Fact]
    public async Task CalculateInsuranceCoverage_ReturnsZero_WhenPatientNotFound()
    {
        // Act
        var result = await _service.CalculateInsuranceCoverage(99999, null, 100000m);

        // Assert
        result.Should().Be(0);
    }

    [Fact]
    public async Task CalculateInsuranceCoverage_ReturnsSeventyPercent_ForBasicInsurance()
    {
        // Arrange
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = 1);
        _context.Insurances.Add(insurance);
        await _context.SaveChangesAsync();

        var patient = TestDataBuilder.CreatePatient(p => p.InsuranceId = insurance.InsuranceId);
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var totalCost = 100000m;
        var expectedCoverage = totalCost * 0.70m;

        // Act
        var result = await _service.CalculateInsuranceCoverage(patient.PatientId, null, totalCost);

        // Assert
        result.Should().Be(expectedCoverage);
    }

    [Fact]
    public async Task CalculateInsuranceCoverage_ReturnsNinetyPercent_ForSupplementaryInsurance()
    {
        // Arrange
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = 2);
        _context.Insurances.Add(insurance);
        await _context.SaveChangesAsync();

        var patient = TestDataBuilder.CreatePatient(p => p.InsuranceId = insurance.InsuranceId);
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var totalCost = 100000m;
        var expectedCoverage = totalCost * 0.90m;

        // Act
        var result = await _service.CalculateInsuranceCoverage(patient.PatientId, null, totalCost);

        // Assert
        result.Should().Be(expectedCoverage);
    }

    [Fact]
    public async Task CalculateInsuranceCoverage_ReturnsFiftyPercent_ForDefaultInsurance()
    {
        // Arrange
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = 3);
        _context.Insurances.Add(insurance);
        await _context.SaveChangesAsync();

        var patient = TestDataBuilder.CreatePatient(p => p.InsuranceId = insurance.InsuranceId);
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var totalCost = 100000m;
        var expectedCoverage = totalCost * 0.50m;

        // Act
        var result = await _service.CalculateInsuranceCoverage(patient.PatientId, null, totalCost);

        // Assert
        result.Should().Be(expectedCoverage);
    }

    [Fact]
    public async Task CalculateInsuranceCoverage_CapsCoverageAtTotalCost()
    {
        // Arrange
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = 2); // 90% coverage
        _context.Insurances.Add(insurance);
        await _context.SaveChangesAsync();

        var patient = TestDataBuilder.CreatePatient(p => p.InsuranceId = insurance.InsuranceId);
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var totalCost = 100000m;

        // Act
        var result = await _service.CalculateInsuranceCoverage(patient.PatientId, null, totalCost);

        // Assert
        result.Should().BeLessThanOrEqualTo(totalCost);
    }

    [Fact]
    public async Task CalculateInsuranceCoverage_HandlesServiceId_WhenProvided()
    {
        // Arrange
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = 1);
        var service = TestDataBuilder.CreateService();
        _context.Insurances.Add(insurance);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        var patient = TestDataBuilder.CreatePatient(p => p.InsuranceId = insurance.InsuranceId);
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var totalCost = 100000m;
        var expectedCoverage = totalCost * 0.70m;

        // Act
        var result = await _service.CalculateInsuranceCoverage(patient.PatientId, service.ServiceId, totalCost);

        // Assert
        result.Should().Be(expectedCoverage);
    }

    [Fact]
    public async Task CalculateInsuranceCoverage_ReturnsZero_WhenExceptionOccurs()
    {
        // Arrange - Create a context that will throw an exception
        var invalidContext = DbContextFactory.CreateInMemoryContext();
        invalidContext.Dispose(); // Dispose to cause exception

        var service = new BillingService(
            invalidContext,
            _mockLogger.Object,
            _mockAuditService.Object);

        // Act
        var result = await service.CalculateInsuranceCoverage(1, null, 100000m);

        // Assert
        result.Should().Be(0);
    }

    #endregion

    #region GenerateBillFromAppointment Tests

    [Fact]
    public async Task GenerateBillFromAppointment_ThrowsArgumentException_WhenAppointmentNotFound()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await _service.GenerateBillFromAppointment(99999, 1));
    }

    [Fact]
    public async Task GenerateBillFromAppointment_ThrowsInvalidOperationException_WhenAppointmentNotCompleted()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService(s => s.Price = 100000m);
        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.ServiceId = service.ServiceId;
            a.AppointmentStatusId = 1; // Not completed
        });

        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _service.GenerateBillFromAppointment(appointment.AppointmentId, 1));
    }

    [Fact]
    public async Task GenerateBillFromAppointment_ThrowsInvalidOperationException_WhenBillAlreadyExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService(s => s.Price = 100000m);
        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.ServiceId = service.ServiceId;
            a.AppointmentStatusId = 2; // Completed
        });
        var existingBill = TestDataBuilder.CreateBill(b =>
        {
            b.AppointmentId = appointment.AppointmentId;
            b.PatientId = patient.PatientId;
        });

        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.Appointments.Add(appointment);
        _context.Bills.Add(existingBill);
        await _context.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _service.GenerateBillFromAppointment(appointment.AppointmentId, 1));
    }

    [Fact]
    public async Task GenerateBillFromAppointment_GeneratesBill_WhenAppointmentIsCompleted()
    {
        // Arrange
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = 1);
        var patient = TestDataBuilder.CreatePatient(p => p.InsuranceId = insurance.InsuranceId);
        var service = TestDataBuilder.CreateService(s => s.Price = 100000m);
        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.ServiceId = service.ServiceId;
            a.AppointmentStatusId = 2; // Completed
        });

        _context.Insurances.Add(insurance);
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        var createdBy = 1;

        // Act
        var result = await _service.GenerateBillFromAppointment(appointment.AppointmentId, createdBy);

        // Assert
        result.Should().NotBeNull();
        result!.PatientId.Should().Be(patient.PatientId);
        result.ServiceId.Should().Be(service.ServiceId);
        result.AppointmentId.Should().Be(appointment.AppointmentId);
        result.TotalCost.Should().Be(100000m);
        result.InsuranceCoverageAmount.Should().Be(70000m); // 70% of 100000
        result.PatientPayAmount.Should().Be(30000m);
        result.BillStatusId.Should().Be(1); // Pending
        result.IsPaid.Should().BeFalse();
        result.WorkflowSource.Should().Be("Appointment");
        result.BillNumber.Should().NotBeNullOrEmpty();
        result.GeneratedBy.Should().Be(createdBy);
        result.CreatedBy.Should().Be(createdBy);
    }

    [Fact]
    public async Task GenerateBillFromAppointment_CalculatesInsuranceCoverage_Correctly()
    {
        // Arrange
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = 2); // 90% coverage
        var patient = TestDataBuilder.CreatePatient(p => p.InsuranceId = insurance.InsuranceId);
        var service = TestDataBuilder.CreateService(s => s.Price = 200000m);
        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.ServiceId = service.ServiceId;
            a.AppointmentStatusId = 2; // Completed
        });

        _context.Insurances.Add(insurance);
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GenerateBillFromAppointment(appointment.AppointmentId, 1);

        // Assert
        result.Should().NotBeNull();
        result!.InsuranceCoverageAmount.Should().Be(180000m); // 90% of 200000
        result.PatientPayAmount.Should().Be(20000m);
    }

    [Fact]
    public async Task GenerateBillFromAppointment_HandlesServiceWithoutPrice()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService(s => s.Price = 0m);
        var appointment = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient.PatientId;
            a.ServiceId = service.ServiceId;
            a.AppointmentStatusId = 2; // Completed
        });

        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GenerateBillFromAppointment(appointment.AppointmentId, 1);

        // Assert
        result.Should().NotBeNull();
        result!.TotalCost.Should().Be(0m);
        result.InsuranceCoverageAmount.Should().Be(0m);
        result.PatientPayAmount.Should().Be(0m);
    }

    [Fact]
    public async Task GenerateBillFromAppointment_GeneratesUniqueBillNumber()
    {
        // Arrange
        var patient1 = TestDataBuilder.CreatePatient();
        var patient2 = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var appointment1 = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient1.PatientId;
            a.ServiceId = service.ServiceId;
            a.AppointmentStatusId = 2;
        });
        var appointment2 = TestDataBuilder.CreateAppointment(a =>
        {
            a.PatientId = patient2.PatientId;
            a.ServiceId = service.ServiceId;
            a.AppointmentStatusId = 2;
        });

        _context.Patients.AddRange(patient1, patient2);
        _context.Services.Add(service);
        _context.Appointments.AddRange(appointment1, appointment2);
        await _context.SaveChangesAsync();

        // Act
        var bill1 = await _service.GenerateBillFromAppointment(appointment1.AppointmentId, 1);
        var bill2 = await _service.GenerateBillFromAppointment(appointment2.AppointmentId, 1);

        // Assert
        bill1!.BillNumber.Should().NotBeNullOrEmpty();
        bill2!.BillNumber.Should().NotBeNullOrEmpty();
        bill1.BillNumber.Should().NotBe(bill2.BillNumber);
    }

    #endregion

    #region GenerateBillFromVisit Tests

    [Fact]
    public async Task GenerateBillFromVisit_ThrowsArgumentException_WhenVisitNotFound()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await _service.GenerateBillFromVisit(99999, 1));
    }

    [Fact]
    public async Task GenerateBillFromVisit_ThrowsInvalidOperationException_WhenVisitNotCompleted()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var visit = TestDataBuilder.CreateVisit(v =>
        {
            v.PatientId = patient.PatientId;
            v.VisitStatus = "Scheduled";
        });

        _context.Patients.Add(patient);
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _service.GenerateBillFromVisit(visit.VisitId, 1));
    }

    [Fact]
    public async Task GenerateBillFromVisit_ThrowsInvalidOperationException_WhenBillAlreadyExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var visit = TestDataBuilder.CreateVisit(v =>
        {
            v.PatientId = patient.PatientId;
            v.VisitStatus = "Completed";
        });
        var existingBill = TestDataBuilder.CreateBill(b =>
        {
            b.VisitId = visit.VisitId;
            b.PatientId = patient.PatientId;
        });

        _context.Patients.Add(patient);
        _context.Visits.Add(visit);
        _context.Bills.Add(existingBill);
        await _context.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _service.GenerateBillFromVisit(visit.VisitId, 1));
    }

    [Fact]
    public async Task GenerateBillFromVisit_GeneratesBill_WhenVisitIsCompleted()
    {
        // Arrange
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = 1);
        var patient = TestDataBuilder.CreatePatient(p => p.InsuranceId = insurance.InsuranceId);
        var service1 = TestDataBuilder.CreateService(s => s.Price = 50000m);
        var service2 = TestDataBuilder.CreateService(s => s.Price = 30000m);
        var employee = TestDataBuilder.CreateEmployee();
        var visit = TestDataBuilder.CreateVisit(v =>
        {
            v.PatientId = patient.PatientId;
            v.VisitStatus = "Completed";
        });

        var visitService1 = new PatientVisitService
        {
            VisitId = visit.VisitId,
            ServiceId = service1.ServiceId,
            EmployeeId = employee.EmployeeId,
            Description = "Service 1",
            CreatedAt = DateTime.UtcNow
        };
        var visitService2 = new PatientVisitService
        {
            VisitId = visit.VisitId,
            ServiceId = service2.ServiceId,
            EmployeeId = employee.EmployeeId,
            Description = "Service 2",
            CreatedAt = DateTime.UtcNow
        };

        _context.Insurances.Add(insurance);
        _context.Patients.Add(patient);
        _context.Services.AddRange(service1, service2);
        _context.Employees.Add(employee);
        _context.Visits.Add(visit);
        _context.PatientVisitServices.AddRange(visitService1, visitService2);
        await _context.SaveChangesAsync();

        var createdBy = 1;

        // Act
        var result = await _service.GenerateBillFromVisit(visit.VisitId, createdBy);

        // Assert
        result.Should().NotBeNull();
        result!.PatientId.Should().Be(patient.PatientId);
        result.VisitId.Should().Be(visit.VisitId);
        result.TotalCost.Should().Be(80000m); // 50000 + 30000
        result.InsuranceCoverageAmount.Should().Be(56000m); // 70% of 80000
        result.PatientPayAmount.Should().Be(24000m);
        result.BillStatusId.Should().Be(1); // Pending
        result.IsPaid.Should().BeFalse();
        result.WorkflowSource.Should().Be("Visit");
        result.BillNumber.Should().NotBeNullOrEmpty();
        result.GeneratedBy.Should().Be(createdBy);
        result.CreatedBy.Should().Be(createdBy);
    }

    [Fact]
    public async Task GenerateBillFromVisit_HandlesVisitWithNoServices()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var visit = TestDataBuilder.CreateVisit(v =>
        {
            v.PatientId = patient.PatientId;
            v.VisitStatus = "Completed";
        });

        _context.Patients.Add(patient);
        _context.Visits.Add(visit);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GenerateBillFromVisit(visit.VisitId, 1);

        // Assert
        result.Should().NotBeNull();
        result!.TotalCost.Should().Be(0m);
        result.InsuranceCoverageAmount.Should().Be(0m);
        result.PatientPayAmount.Should().Be(0m);
    }

    #endregion

    #region CalculateOutstandingBalance Tests

    [Fact]
    public async Task CalculateOutstandingBalance_ReturnsZero_WhenBillNotFound()
    {
        // Act
        var result = await _service.CalculateOutstandingBalance(99999);

        // Assert
        result.Should().Be(0);
    }

    [Fact]
    public async Task CalculateOutstandingBalance_ReturnsFullAmount_WhenNoPayments()
    {
        // Arrange
        var bill = TestDataBuilder.CreateBill(b => b.PatientPayAmount = 100000m);
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.CalculateOutstandingBalance(bill.Id);

        // Assert
        result.Should().Be(100000m);
    }

    [Fact]
    public async Task CalculateOutstandingBalance_ReturnsRemainingBalance_WhenPartialPayments()
    {
        // Arrange
        var bill = TestDataBuilder.CreateBill(b => b.PatientPayAmount = 100000m);
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        var payment1 = new BillPayment
        {
            BillId = bill.Id,
            PaymentId = 1,
            TotalPaid = 30000m,
            PaidAt = DateTime.UtcNow,
            CreatedBy = 1,
            CreatedAt = DateTime.UtcNow,
            ReferenceNumber = "REF001"
        };
        var payment2 = new BillPayment
        {
            BillId = bill.Id,
            PaymentId = 2,
            TotalPaid = 20000m,
            PaidAt = DateTime.UtcNow,
            CreatedBy = 1,
            CreatedAt = DateTime.UtcNow,
            ReferenceNumber = "REF002"
        };

        _context.BillPayments.AddRange(payment1, payment2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.CalculateOutstandingBalance(bill.Id);

        // Assert
        result.Should().Be(50000m); // 100000 - 30000 - 20000
    }

    [Fact]
    public async Task CalculateOutstandingBalance_ReturnsZero_WhenFullyPaid()
    {
        // Arrange
        var bill = TestDataBuilder.CreateBill(b => b.PatientPayAmount = 100000m);
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        var payment = new BillPayment
        {
            BillId = bill.Id,
            PaymentId = 1,
            TotalPaid = 100000m,
            PaidAt = DateTime.UtcNow,
            CreatedBy = 1,
            CreatedAt = DateTime.UtcNow,
            ReferenceNumber = "REF001"
        };

        _context.BillPayments.Add(payment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.CalculateOutstandingBalance(bill.Id);

        // Assert
        result.Should().Be(0);
    }

    #endregion

    #region ValidatePaymentAmount Tests

    [Fact]
    public async Task ValidatePaymentAmount_ReturnsFalse_WhenAmountIsZero()
    {
        // Arrange
        var bill = TestDataBuilder.CreateBill(b => b.PatientPayAmount = 100000m);
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ValidatePaymentAmount(bill.Id, 0);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task ValidatePaymentAmount_ReturnsFalse_WhenAmountIsNegative()
    {
        // Arrange
        var bill = TestDataBuilder.CreateBill(b => b.PatientPayAmount = 100000m);
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ValidatePaymentAmount(bill.Id, -100);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task ValidatePaymentAmount_ReturnsTrue_WhenAmountIsValid()
    {
        // Arrange
        var bill = TestDataBuilder.CreateBill(b => b.PatientPayAmount = 100000m);
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ValidatePaymentAmount(bill.Id, 50000m);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task ValidatePaymentAmount_ReturnsFalse_WhenAmountExceedsBalance()
    {
        // Arrange
        var bill = TestDataBuilder.CreateBill(b => b.PatientPayAmount = 100000m);
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ValidatePaymentAmount(bill.Id, 150000m);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task ValidatePaymentAmount_ReturnsTrue_WhenAmountEqualsBalance()
    {
        // Arrange
        var bill = TestDataBuilder.CreateBill(b => b.PatientPayAmount = 100000m);
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ValidatePaymentAmount(bill.Id, 100000m);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task ValidatePaymentAmount_ConsidersExistingPayments()
    {
        // Arrange
        var bill = TestDataBuilder.CreateBill(b => b.PatientPayAmount = 100000m);
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        var payment = new BillPayment
        {
            BillId = bill.Id,
            PaymentId = 1,
            TotalPaid = 30000m,
            PaidAt = DateTime.UtcNow,
            CreatedBy = 1,
            CreatedAt = DateTime.UtcNow,
            ReferenceNumber = "REF001"
        };
        _context.BillPayments.Add(payment);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.ValidatePaymentAmount(bill.Id, 70000m);

        // Assert
        result.Should().BeTrue(); // 70000 is valid (remaining balance is 70000)
    }

    #endregion

    #region RecordPayment Tests

    [Fact]
    public async Task RecordPayment_ThrowsArgumentException_WhenBillNotFound()
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await _service.RecordPayment(99999, 10000m, null, null, 1));
    }

    [Fact]
    public async Task RecordPayment_ThrowsInvalidOperationException_WhenPaymentExceedsBalance()
    {
        // Arrange
        var bill = TestDataBuilder.CreateBill(b => b.PatientPayAmount = 100000m);
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _service.RecordPayment(bill.Id, 150000m, null, null, 1));
    }

    [Fact]
    public async Task RecordPayment_RecordsPayment_AndUpdatesBillStatusToPartial()
    {
        // Arrange
        var bill = TestDataBuilder.CreateBill(b =>
        {
            b.PatientPayAmount = 100000m;
            b.BillStatusId = 1; // Pending
            b.IsPaid = false;
        });
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        var paymentMethodId = 1;
        var bankAccountId = 1;
        var createdBy = 1;

        // Act
        var result = await _service.RecordPayment(bill.Id, 50000m, paymentMethodId, bankAccountId, createdBy);

        // Assert
        result.Should().NotBeNull();
        result!.BillId.Should().Be(bill.Id);
        result.PaymentId.Should().Be(1);
        result.TotalPaid.Should().Be(50000m);
        result.BankAccountId.Should().Be(bankAccountId);
        result.CreatedBy.Should().Be(createdBy);

        // Verify bill status updated
        var updatedBill = await _context.Bills.FindAsync(bill.Id);
        updatedBill.Should().NotBeNull();
        updatedBill!.BillStatusId.Should().Be(3); // Partial
        updatedBill.IsPaid.Should().BeFalse();
        updatedBill.UpdatedBy.Should().Be(createdBy);
    }

    [Fact]
    public async Task RecordPayment_MarksBillAsPaid_WhenPaymentEqualsBalance()
    {
        // Arrange
        var bill = TestDataBuilder.CreateBill(b =>
        {
            b.PatientPayAmount = 100000m;
            b.BillStatusId = 1; // Pending
            b.IsPaid = false;
        });
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.RecordPayment(bill.Id, 100000m, null, null, 1);

        // Assert
        result.Should().NotBeNull();

        // Verify bill status updated
        var updatedBill = await _context.Bills.FindAsync(bill.Id);
        updatedBill.Should().NotBeNull();
        updatedBill!.BillStatusId.Should().Be(4); // Paid
        updatedBill.IsPaid.Should().BeTrue();
    }

    [Fact]
    public async Task RecordPayment_MarksBillAsPaid_WhenPaymentExceedsBalance()
    {
        // Arrange
        var bill = TestDataBuilder.CreateBill(b =>
        {
            b.PatientPayAmount = 100000m;
            b.BillStatusId = 1; // Pending
            b.IsPaid = false;
        });
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        var payment = new BillPayment
        {
            BillId = bill.Id,
            PaymentId = 1,
            TotalPaid = 50000m,
            PaidAt = DateTime.UtcNow,
            CreatedBy = 1,
            CreatedAt = DateTime.UtcNow,
            ReferenceNumber = "REF001"
        };
        _context.BillPayments.Add(payment);
        await _context.SaveChangesAsync();

        // Act - Pay remaining balance
        var result = await _service.RecordPayment(bill.Id, 50000m, null, null, 1);

        // Assert
        result.Should().NotBeNull();

        // Verify bill status updated
        var updatedBill = await _context.Bills.FindAsync(bill.Id);
        updatedBill.Should().NotBeNull();
        updatedBill!.BillStatusId.Should().Be(4); // Paid
        updatedBill.IsPaid.Should().BeTrue();
    }

    [Fact]
    public async Task RecordPayment_GeneratesSequentialPaymentIds()
    {
        // Arrange
        var bill = TestDataBuilder.CreateBill(b => b.PatientPayAmount = 100000m);
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        // Act
        var payment1 = await _service.RecordPayment(bill.Id, 30000m, null, null, 1);
        var payment2 = await _service.RecordPayment(bill.Id, 30000m, null, null, 1);
        var payment3 = await _service.RecordPayment(bill.Id, 40000m, null, null, 1);

        // Assert
        payment1!.PaymentId.Should().Be(1);
        payment2!.PaymentId.Should().Be(2);
        payment3!.PaymentId.Should().Be(3);
    }

    #endregion

    #region GenerateBillNumber Tests

    [Fact]
    public async Task GenerateBillNumber_GeneratesUniqueBillNumber()
    {
        // Act
        var billNumber1 = await _service.GenerateBillNumber();
        var billNumber2 = await _service.GenerateBillNumber();

        // Assert
        billNumber1.Should().NotBeNullOrEmpty();
        billNumber2.Should().NotBeNullOrEmpty();
        billNumber1.Should().NotBe(billNumber2);
    }

    [Fact]
    public async Task GenerateBillNumber_FormatIncludesDateAndSequence()
    {
        // Act
        var billNumber = await _service.GenerateBillNumber();

        // Assert
        billNumber.Should().StartWith("BILL-");
        billNumber.Should().MatchRegex(@"^BILL-\d{8}-\d{4}$");
    }

    [Fact]
    public async Task GenerateBillNumber_SequentialNumbersForSameDay()
    {
        // Arrange
        var bill1 = TestDataBuilder.CreateBill();
        var bill2 = TestDataBuilder.CreateBill();
        _context.Bills.AddRange(bill1, bill2);
        await _context.SaveChangesAsync();

        // Act
        var billNumber1 = await _service.GenerateBillNumber();
        var billNumber2 = await _service.GenerateBillNumber();

        // Assert
        var sequence1 = int.Parse(billNumber1.Split('-').Last());
        var sequence2 = int.Parse(billNumber2.Split('-').Last());
        sequence2.Should().BeGreaterThan(sequence1);
    }

    #endregion

    #region UpdateBillStatus Tests

    [Fact]
    public async Task UpdateBillStatus_DoesNothing_WhenBillNotFound()
    {
        // Act
        await _service.UpdateBillStatus(99999, 1);

        // Assert - Should not throw
        var bill = await _context.Bills.FindAsync(99999L);
        bill.Should().BeNull();
    }

    [Fact]
    public async Task UpdateBillStatus_UpdatesToPaid_WhenFullyPaid()
    {
        // Arrange
        var bill = TestDataBuilder.CreateBill(b =>
        {
            b.PatientPayAmount = 100000m;
            b.BillStatusId = 1; // Pending
            b.IsPaid = false;
        });
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        var payment = new BillPayment
        {
            BillId = bill.Id,
            PaymentId = 1,
            TotalPaid = 100000m,
            PaidAt = DateTime.UtcNow,
            CreatedBy = 1,
            CreatedAt = DateTime.UtcNow,
            ReferenceNumber = "REF001"
        };
        _context.BillPayments.Add(payment);
        await _context.SaveChangesAsync();

        // Act
        await _service.UpdateBillStatus(bill.Id, 1);

        // Assert
        var updatedBill = await _context.Bills.FindAsync(bill.Id);
        updatedBill.Should().NotBeNull();
        updatedBill!.BillStatusId.Should().Be(4); // Paid
        updatedBill.IsPaid.Should().BeTrue();
    }

    [Fact]
    public async Task UpdateBillStatus_UpdatesToPartial_WhenPartiallyPaid()
    {
        // Arrange
        var bill = TestDataBuilder.CreateBill(b =>
        {
            b.PatientPayAmount = 100000m;
            b.BillStatusId = 1; // Pending
            b.IsPaid = false;
        });
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        var payment = new BillPayment
        {
            BillId = bill.Id,
            PaymentId = 1,
            TotalPaid = 50000m,
            PaidAt = DateTime.UtcNow,
            CreatedBy = 1,
            CreatedAt = DateTime.UtcNow,
            ReferenceNumber = "REF001"
        };
        _context.BillPayments.Add(payment);
        await _context.SaveChangesAsync();

        // Act
        await _service.UpdateBillStatus(bill.Id, 1);

        // Assert
        var updatedBill = await _context.Bills.FindAsync(bill.Id);
        updatedBill.Should().NotBeNull();
        updatedBill!.BillStatusId.Should().Be(3); // Partial
        updatedBill.IsPaid.Should().BeFalse();
    }

    [Fact]
    public async Task UpdateBillStatus_UpdatesToOverdue_WhenDueDatePassed()
    {
        // Arrange
        var bill = TestDataBuilder.CreateBill(b =>
        {
            b.PatientPayAmount = 100000m;
            b.BillStatusId = 1; // Pending
            b.IsPaid = false;
            b.DueDate = DateTime.UtcNow.AddDays(-1); // Overdue
        });
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        // Act
        await _service.UpdateBillStatus(bill.Id, 1);

        // Assert
        var updatedBill = await _context.Bills.FindAsync(bill.Id);
        updatedBill.Should().NotBeNull();
        updatedBill!.BillStatusId.Should().Be(7); // Overdue
        updatedBill.IsPaid.Should().BeFalse();
    }

    [Fact]
    public async Task UpdateBillStatus_UpdatesToPending_WhenNoPaymentsAndNotOverdue()
    {
        // Arrange
        var bill = TestDataBuilder.CreateBill(b =>
        {
            b.PatientPayAmount = 100000m;
            b.BillStatusId = 3; // Partial (incorrect status)
            b.IsPaid = false;
            b.DueDate = DateTime.UtcNow.AddDays(30); // Not overdue
        });
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        // Act
        await _service.UpdateBillStatus(bill.Id, 1);

        // Assert
        var updatedBill = await _context.Bills.FindAsync(bill.Id);
        updatedBill.Should().NotBeNull();
        updatedBill!.BillStatusId.Should().Be(1); // Pending
        updatedBill.IsPaid.Should().BeFalse();
    }

    [Fact]
    public async Task UpdateBillStatus_DoesNotUpdate_WhenStatusIsAlreadyCorrect()
    {
        // Arrange
        var bill = TestDataBuilder.CreateBill(b =>
        {
            b.PatientPayAmount = 100000m;
            b.BillStatusId = 4; // Paid
            b.IsPaid = true;
        });
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        var payment = new BillPayment
        {
            BillId = bill.Id,
            PaymentId = 1,
            TotalPaid = 100000m,
            PaidAt = DateTime.UtcNow,
            CreatedBy = 1,
            CreatedAt = DateTime.UtcNow,
            ReferenceNumber = "REF001"
        };
        _context.BillPayments.Add(payment);
        await _context.SaveChangesAsync();

        var originalUpdatedAt = bill.UpdatedAt;

        // Act
        await _service.UpdateBillStatus(bill.Id, 1);

        // Assert - Status should remain the same
        var updatedBill = await _context.Bills.FindAsync(bill.Id);
        updatedBill.Should().NotBeNull();
        updatedBill!.BillStatusId.Should().Be(4); // Paid
        updatedBill.IsPaid.Should().BeTrue();
    }

    #endregion

    #region GetBillSummary Tests

    [Fact]
    public async Task GetBillSummary_ReturnsEmptySummary_WhenNoBills()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetBillSummary(patient.PatientId);

        // Assert
        result.Should().NotBeNull();
        result.TotalBilled.Should().Be(0);
        result.TotalPaid.Should().Be(0);
        result.OutstandingBalance.Should().Be(0);
        result.BillsCount.Should().Be(0);
        result.PaidBillsCount.Should().Be(0);
        result.OverdueBillsCount.Should().Be(0);
    }

    [Fact]
    public async Task GetBillSummary_CalculatesSummary_Correctly()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var bill1 = TestDataBuilder.CreateBill(b =>
        {
            b.PatientId = patient.PatientId;
            b.TotalCost = 100000m;
            b.PatientPayAmount = 100000m;
            b.IsPaid = true;
            b.DueDate = DateTime.UtcNow.AddDays(30);
        });
        var bill2 = TestDataBuilder.CreateBill(b =>
        {
            b.PatientId = patient.PatientId;
            b.TotalCost = 200000m;
            b.PatientPayAmount = 150000m;
            b.IsPaid = false;
            b.DueDate = DateTime.UtcNow.AddDays(30);
        });
        var bill3 = TestDataBuilder.CreateBill(b =>
        {
            b.PatientId = patient.PatientId;
            b.TotalCost = 50000m;
            b.PatientPayAmount = 50000m;
            b.IsPaid = false;
            b.DueDate = DateTime.UtcNow.AddDays(-1); // Overdue
        });

        _context.Bills.AddRange(bill1, bill2, bill3);
        await _context.SaveChangesAsync();

        var payment1 = new BillPayment
        {
            BillId = bill1.Id,
            PaymentId = 1,
            TotalPaid = 100000m,
            PaidAt = DateTime.UtcNow,
            CreatedBy = 1,
            CreatedAt = DateTime.UtcNow,
            ReferenceNumber = "REF001"
        };
        var payment2 = new BillPayment
        {
            BillId = bill2.Id,
            PaymentId = 1,
            TotalPaid = 50000m,
            PaidAt = DateTime.UtcNow,
            CreatedBy = 1,
            CreatedAt = DateTime.UtcNow,
            ReferenceNumber = "REF002"
        };

        _context.BillPayments.AddRange(payment1, payment2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetBillSummary(patient.PatientId);

        // Assert
        result.Should().NotBeNull();
        result.TotalBilled.Should().Be(350000m); // 100000 + 200000 + 50000
        result.TotalPaid.Should().Be(150000m); // 100000 + 50000
        result.OutstandingBalance.Should().Be(200000m); // (100000-100000) + (150000-50000) + (50000-0)
        result.BillsCount.Should().Be(3);
        result.PaidBillsCount.Should().Be(1);
        result.OverdueBillsCount.Should().Be(1);
    }

    [Fact]
    public async Task GetBillSummary_ReturnsEmptySummary_WhenPatientNotFound()
    {
        // Act
        var result = await _service.GetBillSummary(99999);

        // Assert
        result.Should().NotBeNull();
        result.TotalBilled.Should().Be(0);
        result.TotalPaid.Should().Be(0);
        result.OutstandingBalance.Should().Be(0);
        result.BillsCount.Should().Be(0);
    }

    [Fact]
    public async Task GetBillSummary_HandlesException_Gracefully()
    {
        // Arrange - Create a context that will throw an exception
        var invalidContext = DbContextFactory.CreateInMemoryContext();
        invalidContext.Dispose(); // Dispose to cause exception

        var service = new BillingService(
            invalidContext,
            _mockLogger.Object,
            _mockAuditService.Object);

        // Act
        var result = await service.GetBillSummary(1);

        // Assert
        result.Should().NotBeNull();
        result.TotalBilled.Should().Be(0);
        result.TotalPaid.Should().Be(0);
        result.OutstandingBalance.Should().Be(0);
    }

    #endregion
}



