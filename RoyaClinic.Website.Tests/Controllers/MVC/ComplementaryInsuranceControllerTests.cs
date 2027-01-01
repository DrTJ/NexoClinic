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

public class ComplementaryInsuranceControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<IWebHostEnvironment> _mockWebHostEnvironment;
    private readonly ComplementaryInsuranceController _controller;

    public ComplementaryInsuranceControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockWebHostEnvironment = new Mock<IWebHostEnvironment>();
        _mockWebHostEnvironment.Setup(x => x.ContentRootPath).Returns("/test");
        _controller = new ComplementaryInsuranceController(_context, _mockWebHostEnvironment.Object);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithComplementaryInsurances()
    {
        // Arrange
        var insurance = new ComplementaryInsurance
        {
            ComplementaryInsuranceId = 1,
            InsuranceName = "Test Insurance",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.ComplementaryInsurances.Add(insurance);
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
        var insurance = new ComplementaryInsurance
        {
            ComplementaryInsuranceId = 1,
            InsuranceName = "Test Insurance",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.ComplementaryInsurances.Add(insurance);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Details(insurance.ComplementaryInsuranceId);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Create Tests

    [Fact]
    public void Create_GET_ReturnsView()
    {
        // Act
        var result = _controller.Create();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Create_POST_ReturnsRedirect_WhenModelIsValid()
    {
        // Arrange
        var insurance = new ComplementaryInsurance
        {
            ComplementaryInsuranceId = 0, // New insurance
            InsuranceName = "New Insurance",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };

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
        var insurance = new ComplementaryInsurance
        {
            ComplementaryInsuranceId = 1,
            InsuranceName = "Test Insurance",
            IsActive = true,
            IsDeleted = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.ComplementaryInsurances.Add(insurance);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Edit(insurance.ComplementaryInsuranceId);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion
}

