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

public class BillPaymentControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<BillingService> _mockBillingService;
    private readonly Mock<ILogger<BillPaymentController>> _mockLogger;
    private readonly BillPaymentController _controller;

    public BillPaymentControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockBillingService = new Mock<BillingService>(_context, Mock.Of<ILogger<BillingService>>());
        _mockLogger = ControllerTestHelpers.CreateMockLogger<BillPaymentController>();
        _controller = new BillPaymentController(_context, _mockBillingService.Object, _mockLogger.Object);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Create Tests

    [Fact]
    public async Task Create_GET_ReturnsView_WhenBillExists()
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
        var result = await _controller.Create(bill.Id);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Create_GET_ReturnsRedirect_WhenBillIsPaid()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var bill = TestDataBuilder.CreateBill(b =>
        {
            b.PatientId = patient.PatientId;
            b.IsPaid = true;
        });
        _context.Patients.Add(patient);
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Create(bill.Id);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    [Fact]
    public async Task Create_POST_ReturnsRedirect_WhenModelIsValid()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        var bill = TestDataBuilder.CreateBill(b => b.PatientId = patient.PatientId);
        _context.Patients.Add(patient);
        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        _mockBillingService.Setup(x => x.ValidatePaymentAmount(It.IsAny<long>(), It.IsAny<decimal>()))
            .ReturnsAsync(true);
        _mockBillingService.Setup(x => x.RecordPayment(It.IsAny<long>(), It.IsAny<decimal>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<long>()))
            .ReturnsAsync(new BillPayment { BillPaymentId = 1 });

        // Act
        var result = await _controller.Create(bill.Id, 50000m, 1, null, null);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion
}

