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

public class BillsControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<BillingService> _mockBillingService;
    private readonly Mock<ILogger<BillsController>> _mockLogger;
    private readonly Mock<IWebHostEnvironment> _mockWebHostEnvironment;
    private readonly BillsController _controller;

    public BillsControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockBillingService = new Mock<BillingService>(
            _context,
            Mock.Of<ILogger<BillingService>>(),
            Mock.Of<AuditService>());
        _mockLogger = ControllerTestHelpers.CreateMockLogger<BillsController>();
        _mockWebHostEnvironment = new Mock<IWebHostEnvironment>();
        _mockWebHostEnvironment.Setup(x => x.IsDevelopment()).Returns(false);

        _controller = new BillsController(_context, _mockBillingService.Object, _mockLogger.Object);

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

    #region GetBills Tests

    [Fact]
    public async Task GetBills_ReturnsOk_WithBills()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var billStatus = TestDataBuilder.CreateBillStatus();
        var paymentMethod = new PaymentMethod
        {
            PaymentMethodId = 1,
            PaymentMethodName = "Cash",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };

        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.BillStatuses.Add(billStatus);
        _context.PaymentMethods.Add(paymentMethod);
        await _context.SaveChangesAsync();

        var bill = TestDataBuilder.CreateBill(b =>
        {
            b.PatientId = patient.PatientId;
            b.ServiceId = service.ServiceId;
            b.BillStatusId = billStatus.BillStatusId;
            b.PaymentMethodId = paymentMethod.PaymentMethodId;
        });
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.GetBills();

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<IEnumerable<BillDto>>;
        response.Should().NotBeNull();
        response!.Success.Should().BeTrue();
        response.Data.Should().NotBeNull();
        response.Data!.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetBills_ReturnsOk_WithFilteredByPatientId()
    {
        // Arrange
        var patient1 = TestDataBuilder.CreatePatient();
        var patient2 = TestDataBuilder.CreatePatient(p => p.PatientId = 2);
        var service = TestDataBuilder.CreateService();
        var billStatus = TestDataBuilder.CreateBillStatus();
        var paymentMethod = new PaymentMethod
        {
            PaymentMethodId = 1,
            PaymentMethodName = "Cash",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };

        _context.Patients.AddRange(patient1, patient2);
        _context.Services.Add(service);
        _context.BillStatuses.Add(billStatus);
        _context.PaymentMethods.Add(paymentMethod);
        await _context.SaveChangesAsync();

        var bill1 = TestDataBuilder.CreateBill(b =>
        {
            b.PatientId = patient1.PatientId;
            b.ServiceId = service.ServiceId;
            b.BillStatusId = billStatus.BillStatusId;
            b.PaymentMethodId = paymentMethod.PaymentMethodId;
        });
        var bill2 = TestDataBuilder.CreateBill(b =>
        {
            b.Id = 2;
            b.PatientId = patient2.PatientId;
            b.ServiceId = service.ServiceId;
            b.BillStatusId = billStatus.BillStatusId;
            b.PaymentMethodId = paymentMethod.PaymentMethodId;
        });
        _context.Bills.AddRange(bill1, bill2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.GetBills(patient1.PatientId);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<IEnumerable<BillDto>>;
        response.Should().NotBeNull();
        response!.Data.Should().HaveCount(1);
        response.Data!.First().PatientId.Should().Be(patient1.PatientId);
    }

    [Fact]
    public async Task GetBills_ReturnsOk_WithFilteredByStatusId()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var status1 = TestDataBuilder.CreateBillStatus();
        var status2 = TestDataBuilder.CreateBillStatus(s =>
        {
            s.BillStatusId = 2;
            s.StatusName = "Paid";
        });
        var paymentMethod = new PaymentMethod
        {
            PaymentMethodId = 1,
            PaymentMethodName = "Cash",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };

        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.BillStatuses.AddRange(status1, status2);
        _context.PaymentMethods.Add(paymentMethod);
        await _context.SaveChangesAsync();

        var bill1 = TestDataBuilder.CreateBill(b =>
        {
            b.PatientId = patient.PatientId;
            b.ServiceId = service.ServiceId;
            b.BillStatusId = status1.BillStatusId;
            b.PaymentMethodId = paymentMethod.PaymentMethodId;
        });
        var bill2 = TestDataBuilder.CreateBill(b =>
        {
            b.Id = 2;
            b.PatientId = patient.PatientId;
            b.ServiceId = service.ServiceId;
            b.BillStatusId = status2.BillStatusId;
            b.PaymentMethodId = paymentMethod.PaymentMethodId;
        });
        _context.Bills.AddRange(bill1, bill2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.GetBills(null, status1.BillStatusId);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<IEnumerable<BillDto>>;
        response.Should().NotBeNull();
        response!.Data.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetBills_ReturnsStatusCode500_WhenExceptionOccurs()
    {
        // Arrange
        _context.Dispose(); // Dispose to cause exception

        // Act
        var result = await _controller.GetBills();

        // Assert
        result.Should().BeOfType<ObjectResult>();
        var objectResult = result as ObjectResult;
        objectResult!.StatusCode.Should().Be(500);
    }

    #endregion

    #region GetBill Tests

    [Fact]
    public async Task GetBill_ReturnsOk_WhenBillExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var billStatus = TestDataBuilder.CreateBillStatus();
        var paymentMethod = new PaymentMethod
        {
            PaymentMethodId = 1,
            PaymentMethodName = "Cash",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };

        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.BillStatuses.Add(billStatus);
        _context.PaymentMethods.Add(paymentMethod);
        await _context.SaveChangesAsync();

        var bill = TestDataBuilder.CreateBill(b =>
        {
            b.PatientId = patient.PatientId;
            b.ServiceId = service.ServiceId;
            b.BillStatusId = billStatus.BillStatusId;
            b.PaymentMethodId = paymentMethod.PaymentMethodId;
        });
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.GetBill(bill.Id);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<BillDto>;
        response.Should().NotBeNull();
        response!.Success.Should().BeTrue();
        response.Data.Should().NotBeNull();
        response.Data!.BillId.Should().Be(bill.Id);
    }

    [Fact]
    public async Task GetBill_ReturnsNotFound_WhenBillDoesNotExist()
    {
        // Act
        var result = await _controller.GetBill(999);

        // Assert
        result.Should().BeOfType<NotFoundObjectResult>();
        var notFound = result as NotFoundObjectResult;
        var response = notFound!.Value as ApiResponse<BillDto>;
        response.Should().NotBeNull();
        response!.Success.Should().BeFalse();
        response.Message.Should().Be("Bill not found");
    }

    [Fact]
    public async Task GetBill_ReturnsStatusCode500_WhenExceptionOccurs()
    {
        // Arrange
        _context.Dispose(); // Dispose to cause exception

        // Act
        var result = await _controller.GetBill(1);

        // Assert
        result.Should().BeOfType<ObjectResult>();
        var objectResult = result as ObjectResult;
        objectResult!.StatusCode.Should().Be(500);
    }

    #endregion

    #region CreateBill Tests

    [Fact]
    public async Task CreateBill_ReturnsCreated_WhenDataIsValid()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();

        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        _mockBillingService.Setup(x => x.GenerateBillNumber())
            .ReturnsAsync("BILL-20240101-0001");

        var createDto = new CreateBillDto
        {
            PatientId = patient.PatientId,
            ServiceId = service.ServiceId,
            TotalCost = 100000m,
            InsuranceCoverageAmount = 30000m,
            PatientPayAmount = 70000m,
            DueDate = DateTime.UtcNow.AddDays(30)
        };

        // Act
        var result = await _controller.CreateBill(createDto);

        // Assert
        result.Should().BeOfType<CreatedAtActionResult>();
        var createdResult = result as CreatedAtActionResult;
        var response = createdResult!.Value as ApiResponse<BillDto>;
        response.Should().NotBeNull();
        response!.Success.Should().BeTrue();
        response.Message.Should().Be("Bill created");

        var createdBill = await _context.Bills.FirstOrDefaultAsync();
        createdBill.Should().NotBeNull();
        createdBill!.PatientId.Should().Be(patient.PatientId);
        createdBill.BillNumber.Should().Be("BILL-20240101-0001");
    }

    [Fact]
    public async Task CreateBill_ReturnsBadRequest_WhenModelStateIsInvalid()
    {
        // Arrange
        var createDto = new CreateBillDto();
        _controller.ModelState.AddModelError("ServiceId", "Service ID is required");

        // Act
        var result = await _controller.CreateBill(createDto);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequest = result as BadRequestObjectResult;
        var response = badRequest!.Value as ApiResponse<BillDto>;
        response.Should().NotBeNull();
        response!.Success.Should().BeFalse();
        response.Message.Should().Be("Invalid data");
    }

    [Fact]
    public async Task CreateBill_CalculatesPatientPayAmount_WhenNotProvided()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();

        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        _mockBillingService.Setup(x => x.GenerateBillNumber())
            .ReturnsAsync("BILL-20240101-0001");

        var createDto = new CreateBillDto
        {
            PatientId = patient.PatientId,
            ServiceId = service.ServiceId,
            TotalCost = 100000m,
            InsuranceCoverageAmount = 30000m,
            PatientPayAmount = 0, // Not provided
            DueDate = DateTime.UtcNow.AddDays(30)
        };

        // Act
        var result = await _controller.CreateBill(createDto);

        // Assert
        result.Should().BeOfType<CreatedAtActionResult>();
        var createdBill = await _context.Bills.FirstOrDefaultAsync();
        createdBill.Should().NotBeNull();
        createdBill!.PatientPayAmount.Should().Be(70000m); // TotalCost - InsuranceCoverageAmount
    }

    [Fact]
    public async Task CreateBill_ReturnsStatusCode500_WhenExceptionOccurs()
    {
        // Arrange
        _context.Dispose(); // Dispose to cause exception
        var createDto = new CreateBillDto
        {
            PatientId = 1,
            ServiceId = 1,
            TotalCost = 100000m
        };

        // Act
        var result = await _controller.CreateBill(createDto);

        // Assert
        result.Should().BeOfType<ObjectResult>();
        var objectResult = result as ObjectResult;
        objectResult!.StatusCode.Should().Be(500);
    }

    #endregion

    #region UpdateBill Tests

    [Fact]
    public async Task UpdateBill_ReturnsOk_WhenUpdateIsSuccessful()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var billStatus = TestDataBuilder.CreateBillStatus();
        var paymentMethod = new PaymentMethod
        {
            PaymentMethodId = 1,
            PaymentMethodName = "Cash",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };

        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.BillStatuses.Add(billStatus);
        _context.PaymentMethods.Add(paymentMethod);
        await _context.SaveChangesAsync();

        var bill = TestDataBuilder.CreateBill(b =>
        {
            b.PatientId = patient.PatientId;
            b.ServiceId = service.ServiceId;
            b.BillStatusId = billStatus.BillStatusId;
            b.PaymentMethodId = paymentMethod.PaymentMethodId;
            b.TotalCost = 100000m;
        });
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        var updateDto = new UpdateBillDto
        {
            TotalCost = 120000m,
            InsuranceCoverageAmount = 40000m,
            PatientPayAmount = 80000m
        };

        // Act
        var result = await _controller.UpdateBill(bill.Id, updateDto);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<bool>;
        response.Should().NotBeNull();
        response!.Success.Should().BeTrue();

        var updatedBill = await _context.Bills.FindAsync(bill.Id);
        updatedBill.Should().NotBeNull();
        updatedBill!.TotalCost.Should().Be(120000m);
    }

    [Fact]
    public async Task UpdateBill_ReturnsNotFound_WhenBillDoesNotExist()
    {
        // Arrange
        var updateDto = new UpdateBillDto { TotalCost = 120000m };

        // Act
        var result = await _controller.UpdateBill(999, updateDto);

        // Assert
        result.Should().BeOfType<NotFoundObjectResult>();
        var notFound = result as NotFoundObjectResult;
        var response = notFound!.Value as ApiResponse<BillDto>;
        response.Should().NotBeNull();
        response!.Success.Should().BeFalse();
    }

    [Fact]
    public async Task UpdateBill_OnlyUpdatesProvidedFields()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var billStatus = TestDataBuilder.CreateBillStatus();
        var paymentMethod = new PaymentMethod
        {
            PaymentMethodId = 1,
            PaymentMethodName = "Cash",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };

        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.BillStatuses.Add(billStatus);
        _context.PaymentMethods.Add(paymentMethod);
        await _context.SaveChangesAsync();

        var originalTotalCost = 100000m;
        var bill = TestDataBuilder.CreateBill(b =>
        {
            b.PatientId = patient.PatientId;
            b.ServiceId = service.ServiceId;
            b.BillStatusId = billStatus.BillStatusId;
            b.PaymentMethodId = paymentMethod.PaymentMethodId;
            b.TotalCost = originalTotalCost;
        });
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        var updateDto = new UpdateBillDto
        {
            DueDate = DateTime.UtcNow.AddDays(60)
            // TotalCost not provided
        };

        // Act
        var result = await _controller.UpdateBill(bill.Id, updateDto);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var updatedBill = await _context.Bills.FindAsync(bill.Id);
        updatedBill.Should().NotBeNull();
        updatedBill!.TotalCost.Should().Be(originalTotalCost); // Should remain unchanged
        updatedBill.DueDate.Should().BeCloseTo(DateTime.UtcNow.AddDays(60), TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task UpdateBill_ReturnsStatusCode500_WhenExceptionOccurs()
    {
        // Arrange
        _context.Dispose(); // Dispose to cause exception
        var updateDto = new UpdateBillDto { TotalCost = 120000m };

        // Act
        var result = await _controller.UpdateBill(1, updateDto);

        // Assert
        result.Should().BeOfType<ObjectResult>();
        var objectResult = result as ObjectResult;
        objectResult!.StatusCode.Should().Be(500);
    }

    #endregion

    #region RecordPayment Tests

    [Fact]
    public async Task RecordPayment_ReturnsOk_WhenPaymentIsRecorded()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var service = TestDataBuilder.CreateService();
        var billStatus = TestDataBuilder.CreateBillStatus();
        var paymentMethod = new PaymentMethod
        {
            PaymentMethodId = 1,
            PaymentMethodName = "Cash",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };

        _context.Patients.Add(patient);
        _context.Services.Add(service);
        _context.BillStatuses.Add(billStatus);
        _context.PaymentMethods.Add(paymentMethod);
        await _context.SaveChangesAsync();

        var bill = TestDataBuilder.CreateBill(b =>
        {
            b.PatientId = patient.PatientId;
            b.ServiceId = service.ServiceId;
            b.BillStatusId = billStatus.BillStatusId;
            b.PaymentMethodId = paymentMethod.PaymentMethodId;
            b.PatientPayAmount = 100000m;
        });
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        var paymentDto = new RecordPaymentDto
        {
            Amount = 50000m,
            PaymentMethodId = paymentMethod.PaymentMethodId,
            ReferenceNumber = "REF123"
        };

        // Act
        var result = await _controller.RecordPayment(bill.Id, paymentDto);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var response = okResult!.Value as ApiResponse<bool>;
        response.Should().NotBeNull();
        response!.Success.Should().BeTrue();
        response.Message.Should().Be("Payment recorded");

        var payment = await _context.BillPayments.FirstOrDefaultAsync(bp => bp.BillId == bill.Id);
        payment.Should().NotBeNull();
        payment!.TotalPaid.Should().Be(50000m);
    }

    [Fact]
    public async Task RecordPayment_ReturnsNotFound_WhenBillDoesNotExist()
    {
        // Arrange
        var paymentDto = new RecordPaymentDto
        {
            Amount = 50000m,
            PaymentMethodId = 1
        };

        // Act
        var result = await _controller.RecordPayment(999, paymentDto);

        // Assert
        result.Should().BeOfType<NotFoundObjectResult>();
        var notFound = result as NotFoundObjectResult;
        var response = notFound!.Value as ApiResponse<bool>;
        response.Should().NotBeNull();
        response!.Success.Should().BeFalse();
    }

    [Fact]
    public async Task RecordPayment_ReturnsStatusCode500_WhenExceptionOccurs()
    {
        // Arrange
        _context.Dispose(); // Dispose to cause exception
        var paymentDto = new RecordPaymentDto
        {
            Amount = 50000m,
            PaymentMethodId = 1
        };

        // Act
        var result = await _controller.RecordPayment(1, paymentDto);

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

