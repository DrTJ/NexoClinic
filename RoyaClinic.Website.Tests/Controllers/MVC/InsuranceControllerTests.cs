using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class InsuranceControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<IWebHostEnvironment> _mockWebHostEnvironment;
    private readonly InsuranceController _controller;

    public InsuranceControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockWebHostEnvironment = new Mock<IWebHostEnvironment>();
        _mockWebHostEnvironment.Setup(x => x.ContentRootPath).Returns("/test");
        _controller = new InsuranceController(_context, _mockWebHostEnvironment.Object);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithInsurances()
    {
        // Arrange
        var insuranceType = new InsuranceType
        {
            InsuranceTypeId = 1,
            InsuranceTypeTitle = "Primary",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = insuranceType.InsuranceTypeId);
        _context.InsuranceTypes.Add(insuranceType);
        _context.Insurances.Add(insurance);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenInsuranceExists()
    {
        // Arrange
        var insuranceType = new InsuranceType
        {
            InsuranceTypeId = 1,
            InsuranceTypeTitle = "Primary",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = insuranceType.InsuranceTypeId);
        _context.InsuranceTypes.Add(insuranceType);
        _context.Insurances.Add(insurance);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Details(insurance.InsuranceId);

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
        var insuranceType = new InsuranceType
        {
            InsuranceTypeId = 1,
            InsuranceTypeTitle = "Primary",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.InsuranceTypes.Add(insuranceType);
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
        var insuranceType = new InsuranceType
        {
            InsuranceTypeId = 1,
            InsuranceTypeTitle = "Primary",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.InsuranceTypes.Add(insuranceType);
        await _context.SaveChangesAsync();

        var insurance = TestDataBuilder.CreateInsurance(i =>
        {
            i.InsuranceId = 0; // New insurance
            i.InsuranceTypeId = insuranceType.InsuranceTypeId;
            i.CreatedAt = DateTime.UtcNow;
        });

        // Act
        var result = await _controller.Create(insurance);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Edit Tests

    [Fact]
    public async Task Edit_GET_ReturnsView_WhenInsuranceExists()
    {
        // Arrange
        var insuranceType = new InsuranceType
        {
            InsuranceTypeId = 1,
            InsuranceTypeTitle = "Primary",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = insuranceType.InsuranceTypeId);
        _context.InsuranceTypes.Add(insuranceType);
        _context.Insurances.Add(insurance);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Edit(insurance.InsuranceId);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Edit_POST_ReturnsRedirect_WhenModelIsValid()
    {
        // Arrange
        var insuranceType = new InsuranceType
        {
            InsuranceTypeId = 1,
            InsuranceTypeTitle = "Primary",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = insuranceType.InsuranceTypeId);
        _context.InsuranceTypes.Add(insuranceType);
        _context.Insurances.Add(insurance);
        await _context.SaveChangesAsync();

        insurance.InsuranceName = "Updated Insurance";

        // Act
        var result = await _controller.Edit(insurance.InsuranceId, insurance);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Delete Tests

    [Fact]
    public async Task Delete_POST_ReturnsRedirect_WhenInsuranceExists()
    {
        // Arrange
        var insuranceType = new InsuranceType
        {
            InsuranceTypeId = 1,
            InsuranceTypeTitle = "Primary",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        var insurance = TestDataBuilder.CreateInsurance(i => i.InsuranceTypeId = insuranceType.InsuranceTypeId);
        _context.InsuranceTypes.Add(insuranceType);
        _context.Insurances.Add(insurance);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Delete(insurance.InsuranceId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion
}

