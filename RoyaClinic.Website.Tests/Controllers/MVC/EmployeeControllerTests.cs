using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class EmployeeControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly EmployeeController _controller;

    public EmployeeControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _controller = new EmployeeController(_context);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithEmployees()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        _context.Employees.Add(employee);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as List<Employee>;
        model.Should().NotBeNull();
        model!.Should().HaveCount(1);
    }

    [Fact]
    public async Task Index_ReturnsEmptyList_WhenNoEmployees()
    {
        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as List<Employee>;
        model.Should().NotBeNull();
        model!.Should().BeEmpty();
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenEmployeeExists()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        _context.Employees.Add(employee);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Details(employee.EmployeeId);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as Employee;
        model.Should().NotBeNull();
        model!.EmployeeId.Should().Be(employee.EmployeeId);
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
    public async Task Details_ReturnsNotFound_WhenEmployeeDoesNotExist()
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
        var position = new Position
        {
            Id = 1,
            PositionTitle = "Doctor",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.Positions.Add(position);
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
        var employee = TestDataBuilder.CreateEmployee(e =>
        {
            e.EmployeeId = 0; // New employee
            e.CreatedAt = DateTime.UtcNow;
        });

        // Act
        var result = await _controller.Create(employee);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("Index");
    }

    [Fact]
    public async Task Create_POST_ReturnsView_WhenModelIsInvalid()
    {
        // Arrange
        var employee = new Employee { FirstName = "" }; // Invalid
        _controller.ModelState.AddModelError("FirstName", "Required");

        // Act
        var result = await _controller.Create(employee);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Edit Tests

    [Fact]
    public async Task Edit_GET_ReturnsView_WhenEmployeeExists()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        _context.Employees.Add(employee);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Edit(employee.EmployeeId);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as Employee;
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
        var employee = TestDataBuilder.CreateEmployee();
        _context.Employees.Add(employee);
        await _context.SaveChangesAsync();

        employee.FirstName = "Updated Name";

        // Act
        var result = await _controller.Edit(employee.EmployeeId, employee);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    [Fact]
    public async Task Edit_POST_ReturnsNotFound_WhenIdMismatch()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        _context.Employees.Add(employee);
        await _context.SaveChangesAsync();

        var differentEmployee = TestDataBuilder.CreateEmployee(e => e.EmployeeId = 999);

        // Act
        var result = await _controller.Edit(employee.EmployeeId, differentEmployee);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    #endregion

    #region Delete Tests

    [Fact]
    public async Task Delete_POST_ReturnsRedirect_WhenEmployeeExists()
    {
        // Arrange
        var employee = TestDataBuilder.CreateEmployee();
        _context.Employees.Add(employee);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Delete(employee.EmployeeId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        var redirectResult = result as RedirectToActionResult;
        redirectResult!.ActionName.Should().Be("Index");
    }

    [Fact]
    public async Task Delete_POST_HandlesException_WhenEmployeeNotFound()
    {
        // Act
        var result = await _controller.Delete(999);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion
}

