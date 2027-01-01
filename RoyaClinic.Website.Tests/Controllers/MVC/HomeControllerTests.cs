using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class HomeControllerTests
{
    private readonly Mock<ILogger<HomeController>> _mockLogger;
    private readonly HomeController _controller;

    public HomeControllerTests()
    {
        _mockLogger = ControllerTestHelpers.CreateMockLogger<HomeController>();
        _controller = new HomeController(_mockLogger.Object);
        ControllerTestHelpers.SetupControllerContext(_controller);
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

    #region Privacy Tests

    [Fact]
    public void Privacy_ReturnsView()
    {
        // Act
        var result = _controller.Privacy();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Dashboard Tests

    [Fact]
    public async Task Dashboard_ReturnsView_WithDefaultDate()
    {
        // Act
        var result = await _controller.Dashboard(null);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Dashboard_ReturnsView_WithDateParameter()
    {
        // Act
        var result = await _controller.Dashboard(DateTime.Today.ToString("yyyy-MM-dd"));

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Error Tests

    [Fact]
    public void Error_ReturnsView()
    {
        // Arrange
        var mockWebHostEnvironment = new Mock<IWebHostEnvironment>();
        mockWebHostEnvironment.Setup(x => x.IsDevelopment()).Returns(false);

        var httpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext();
        httpContext.RequestServices = new Mock<IServiceProvider>().Object;
        _controller.ControllerContext = new Microsoft.AspNetCore.Mvc.ControllerContext
        {
            HttpContext = httpContext
        };

        // Act
        var result = _controller.Error();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion
}

