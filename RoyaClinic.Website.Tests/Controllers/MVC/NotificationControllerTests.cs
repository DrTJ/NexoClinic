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

public class NotificationControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<NotificationService> _mockNotificationService;
    private readonly NotificationController _controller;

    public NotificationControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockNotificationService = new Mock<NotificationService>(
            _context,
            Mock.Of<ILogger<NotificationService>>(),
            Mock.Of<EmailService>());
        _controller = new NotificationController(_context, _mockNotificationService.Object);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public void Index_ReturnsView()
    {
        // Act
        var result = _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Templates Tests

    [Fact]
    public async Task Templates_ReturnsViewWithTemplates()
    {
        // Arrange
        var template = new NotificationTemplate
        {
            TemplateId = 1,
            TemplateName = "Test Template",
            Subject = "Test Subject",
            Body = "Test Body",
            NotificationType = "Email",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.NotificationTemplates.Add(template);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Templates();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region TemplateDetails Tests

    [Fact]
    public async Task TemplateDetails_ReturnsView_WhenTemplateExists()
    {
        // Arrange
        var template = new NotificationTemplate
        {
            TemplateId = 1,
            TemplateName = "Test Template",
            Subject = "Test Subject",
            Body = "Test Body",
            NotificationType = "Email",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.NotificationTemplates.Add(template);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.TemplateDetails(template.TemplateId);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task TemplateDetails_ReturnsNotFound_WhenIdIsNull()
    {
        // Act
        var result = await _controller.TemplateDetails(null);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    #endregion

    #region CreateTemplate Tests

    [Fact]
    public void CreateTemplate_GET_ReturnsView()
    {
        // Act
        var result = _controller.CreateTemplate();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion
}

