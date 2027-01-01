using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class InsuranceTypeControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly InsuranceTypeController _controller;

    public InsuranceTypeControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _controller = new InsuranceTypeController(_context);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithInsuranceTypes()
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
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenInsuranceTypeExists()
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
        var result = await _controller.Details(insuranceType.InsuranceTypeId);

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
        var insuranceType = new InsuranceType
        {
            InsuranceTypeId = 0, // New insurance type
            InsuranceTypeTitle = "Secondary",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };

        // Act
        var result = await _controller.Create(insuranceType);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Edit Tests

    [Fact]
    public async Task Edit_GET_ReturnsView_WhenInsuranceTypeExists()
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
        var result = await _controller.Edit(insuranceType.InsuranceTypeId);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Delete Tests

    [Fact]
    public async Task Delete_POST_ReturnsRedirect_WhenInsuranceTypeHasNoInsurances()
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
        var result = await _controller.Delete(insuranceType.InsuranceTypeId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion
}

