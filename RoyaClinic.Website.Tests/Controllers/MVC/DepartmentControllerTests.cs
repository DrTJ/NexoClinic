using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class DepartmentControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly DepartmentController _controller;

    public DepartmentControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _controller = new DepartmentController(_context);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithDepartments()
    {
        // Arrange
        var department = TestDataBuilder.CreateDepartment();
        _context.Departments.Add(department);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as List<Department>;
        model.Should().NotBeNull();
        model!.Should().HaveCount(1);
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenDepartmentExists()
    {
        // Arrange
        var department = TestDataBuilder.CreateDepartment();
        _context.Departments.Add(department);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Details(department.DepartmentId);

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
        var branch = TestDataBuilder.CreateClinicBranch();
        _context.ClinicBranches.Add(branch);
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
        var department = TestDataBuilder.CreateDepartment(d =>
        {
            d.DepartmentId = 0; // New department
            d.CreatedAt = DateTime.UtcNow;
        });

        // Act
        var result = await _controller.Create(department);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Edit Tests

    [Fact]
    public async Task Edit_GET_ReturnsView_WhenDepartmentExists()
    {
        // Arrange
        var department = TestDataBuilder.CreateDepartment();
        _context.Departments.Add(department);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Edit(department.DepartmentId);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Edit_POST_ReturnsRedirect_WhenModelIsValid()
    {
        // Arrange
        var department = TestDataBuilder.CreateDepartment();
        _context.Departments.Add(department);
        await _context.SaveChangesAsync();

        department.DepartmentTitle = "Updated Department";

        // Act
        var result = await _controller.Edit(department.DepartmentId, department);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Delete Tests

    [Fact]
    public async Task Delete_POST_ReturnsRedirect_WhenDepartmentExists()
    {
        // Arrange
        var department = TestDataBuilder.CreateDepartment();
        _context.Departments.Add(department);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Delete(department.DepartmentId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion
}

