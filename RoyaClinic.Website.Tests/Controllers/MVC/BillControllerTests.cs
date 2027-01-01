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

public class BillControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<BillingService> _mockBillingService;
    private readonly Mock<ExportService> _mockExportService;
    private readonly Mock<ClinicBranchService> _mockClinicBranchService;
    private readonly Mock<ILogger<BillController>> _mockLogger;
    private readonly BillController _controller;

    public BillControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockBillingService = new Mock<BillingService>(_context, Mock.Of<ILogger<BillingService>>());
        _mockExportService = new Mock<ExportService>(_context);
        _mockClinicBranchService = new Mock<ClinicBranchService>(_context, Mock.Of<Microsoft.AspNetCore.Http.IHttpContextAccessor>());
        _mockLogger = ControllerTestHelpers.CreateMockLogger<BillController>();

        _controller = new BillController(
            _context,
            _mockBillingService.Object,
            _mockExportService.Object,
            _mockClinicBranchService.Object,
            _mockLogger.Object);

        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithBills()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var bill = TestDataBuilder.CreateBill(b => b.PatientId = patient.PatientId);
        _context.Patients.Add(patient);
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        _mockClinicBranchService.Setup(x => x.ApplyClinicBranchFilter(It.IsAny<IQueryable<Bill>>()))
            .Returns((IQueryable<Bill> query) => query);

        _mockBillingService.Setup(x => x.CalculateOutstandingBalance(It.IsAny<long>()))
            .ReturnsAsync(100000m);

        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as List<Bill>;
        model.Should().NotBeNull();
        model!.Should().HaveCount(1);
    }

    [Fact]
    public async Task Index_AppliesSearchFilter()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => p.FirstName = "John");
        var bill = TestDataBuilder.CreateBill(b => 
        {
            b.PatientId = patient.PatientId;
            b.BillNumber = "BILL-001";
        });
        _context.Patients.Add(patient);
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        _mockClinicBranchService.Setup(x => x.ApplyClinicBranchFilter(It.IsAny<IQueryable<Bill>>()))
            .Returns((IQueryable<Bill> query) => query);

        _mockBillingService.Setup(x => x.CalculateOutstandingBalance(It.IsAny<long>()))
            .ReturnsAsync(100000m);

        // Act
        var result = await _controller.Index(searchString: "John");

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Index_AppliesStatusFilter()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var bill = TestDataBuilder.CreateBill(b => 
        {
            b.PatientId = patient.PatientId;
            b.BillStatusId = 1;
        });
        _context.Patients.Add(patient);
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        _mockClinicBranchService.Setup(x => x.ApplyClinicBranchFilter(It.IsAny<IQueryable<Bill>>()))
            .Returns((IQueryable<Bill> query) => query);

        _mockBillingService.Setup(x => x.CalculateOutstandingBalance(It.IsAny<long>()))
            .ReturnsAsync(100000m);

        // Act
        var result = await _controller.Index(statusFilter: 1);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenBillExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var bill = TestDataBuilder.CreateBill(b => b.PatientId = patient.PatientId);
        _context.Patients.Add(patient);
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        _mockBillingService.Setup(x => x.CalculateOutstandingBalance(It.IsAny<long>()))
            .ReturnsAsync(100000m);

        // Act
        var result = await _controller.Details(bill.Id);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as Bill;
        model.Should().NotBeNull();
        model!.Id.Should().Be(bill.Id);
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
    public async Task Details_ReturnsNotFound_WhenBillDoesNotExist()
    {
        // Act
        var result = await _controller.Details(999);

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
        _context.Patients.Add(patient);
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
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var bill = TestDataBuilder.CreateBill(b => 
        {
            b.PatientId = patient.PatientId;
            b.Id = 0; // New bill
        });

        _mockBillingService.Setup(x => x.CalculateInsuranceCoverage(It.IsAny<long>(), It.IsAny<long?>(), It.IsAny<decimal>()))
            .ReturnsAsync(0m);
        _mockBillingService.Setup(x => x.GenerateBillNumber())
            .ReturnsAsync("BILL-001");

        // Act
        var result = await _controller.Create(bill, null, null, null);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("Details");
    }

    [Fact]
    public async Task Create_POST_ReturnsView_WhenModelIsInvalid()
    {
        // Arrange
        var bill = new Bill { PatientId = 999 }; // Invalid patient ID
        _controller.ModelState.AddModelError("PatientId", "Invalid patient");

        // Act
        var result = await _controller.Create(bill, null, null, null);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Edit Tests

    [Fact]
    public async Task Edit_GET_ReturnsView_WhenBillExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var bill = TestDataBuilder.CreateBill(b => b.PatientId = patient.PatientId);
        _context.Patients.Add(patient);
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Edit(bill.Id);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as Bill;
        model.Should().NotBeNull();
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
    public async Task Edit_POST_ReturnsRedirect_WhenModelIsValid()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var bill = TestDataBuilder.CreateBill(b => b.PatientId = patient.PatientId);
        _context.Patients.Add(patient);
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        bill.TotalCost = 200000m;

        // Act
        var result = await _controller.Edit(bill.Id, bill);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Delete Tests

    [Fact]
    public async Task Delete_GET_ReturnsView_WhenBillExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var bill = TestDataBuilder.CreateBill(b => b.PatientId = patient.PatientId);
        _context.Patients.Add(patient);
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Delete(bill.Id);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Delete_POST_ReturnsRedirect_WhenBillHasNoPayments()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var bill = TestDataBuilder.CreateBill(b => b.PatientId = patient.PatientId);
        _context.Patients.Add(patient);
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.DeleteConfirmed(bill.Id);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("Index");
    }

    #endregion
}

