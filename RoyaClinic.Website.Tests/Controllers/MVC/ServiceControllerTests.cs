using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class ServiceControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly ServiceController _controller;

    public ServiceControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _controller = new ServiceController(_context);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithServices()
    {
        // Arrange
        var service = TestDataBuilder.CreateService();
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as List<Service>;
        model.Should().NotBeNull();
        model!.Should().HaveCount(1);
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenServiceExists()
    {
        // Arrange
        var service = TestDataBuilder.CreateService();
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Details(service.ServiceId);

        // Assert
        result.Should().BeOfType<ViewResult>();
        var viewResult = result as ViewResult;
        var model = viewResult!.Model as Service;
        model.Should().NotBeNull();
        model!.ServiceId.Should().Be(service.ServiceId);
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
        var department = TestDataBuilder.CreateDepartment();
        _context.Departments.Add(department);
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
        var service = TestDataBuilder.CreateService(s =>
        {
            s.ServiceId = 0; // New service
            s.CreatedAt = DateTime.UtcNow;
        });

        // Act
        var result = await _controller.Create(service);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Edit Tests

    [Fact]
    public async Task Edit_GET_ReturnsView_WhenServiceExists()
    {
        // Arrange
        var service = TestDataBuilder.CreateService();
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Edit(service.ServiceId);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Edit_POST_ReturnsRedirect_WhenModelIsValid()
    {
        // Arrange
        var service = TestDataBuilder.CreateService();
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        service.Name = "Updated Service";

        // Act
        var result = await _controller.Edit(service.ServiceId, service);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Delete Tests

    [Fact]
    public async Task Delete_POST_ReturnsRedirect_WhenServiceExists()
    {
        // Arrange
        var service = TestDataBuilder.CreateService();
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Delete(service.ServiceId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion
}

