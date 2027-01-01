using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class AuditLogControllerTests
{
    private readonly Mock<AuditService> _mockAuditService;
    private readonly AuditLogController _controller;

    public AuditLogControllerTests()
    {
        _mockAuditService = new Mock<AuditService>(Mock.Of<ClinicDataContext>());
        _controller = new AuditLogController(_mockAuditService.Object);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsView_WithAuditLogs()
    {
        // Arrange
        _mockAuditService.Setup(x => x.QueryAuditLogs(
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<int?>(),
                It.IsAny<string?>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime?>(),
                It.IsAny<int>(),
                It.IsAny<int>()))
            .ReturnsAsync((new List<DAL.Models.AuditLog>(), 0));
        _mockAuditService.Setup(x => x.GetAuditStatistics(It.IsAny<int>()))
            .ReturnsAsync(new Dictionary<string, object>());

        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Index_AppliesFilters()
    {
        // Arrange
        _mockAuditService.Setup(x => x.QueryAuditLogs(
                It.IsAny<string?>(),
                It.IsAny<string?>(),
                It.IsAny<int?>(),
                It.IsAny<string?>(),
                It.IsAny<DateTime?>(),
                It.IsAny<DateTime?>(),
                It.IsAny<int>(),
                It.IsAny<int>()))
            .ReturnsAsync((new List<DAL.Models.AuditLog>(), 0));
        _mockAuditService.Setup(x => x.GetAuditStatistics(It.IsAny<int>()))
            .ReturnsAsync(new Dictionary<string, object>());

        // Act
        var result = await _controller.Index(entityType: "Patient", userId: 1);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenAuditLogExists()
    {
        // Arrange
        var auditLog = new DAL.Models.AuditLog
        {
            Id = 1,
            EntityType = "Patient",
            EntityId = "1",
            Action = "Create",
            Timestamp = DateTime.UtcNow
        };
        _mockAuditService.Setup(x => x.QueryAuditLogs(It.IsAny<int>(), It.IsAny<int>()))
            .ReturnsAsync((new List<DAL.Models.AuditLog> { auditLog }, 1));
        _mockAuditService.Setup(x => x.GetEntityAuditTrail(It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(new List<DAL.Models.AuditLog>());

        // Act
        var result = await _controller.Details(1);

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
}

