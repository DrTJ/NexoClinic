using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class ImportControllerTests
{
    private readonly Mock<ImportService> _mockImportService;
    private readonly ImportController _controller;

    public ImportControllerTests()
    {
        _mockImportService = new Mock<ImportService>(Mock.Of<ClinicDataContext>());
        _controller = new ImportController(_mockImportService.Object);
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

    #region PreviewPatients Tests

    [Fact]
    public async Task PreviewPatients_ReturnsRedirect_WhenFileIsNull()
    {
        // Act
        var result = await _controller.PreviewPatients(null!);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    [Fact]
    public async Task PreviewPatients_ReturnsView_WhenFileIsValid()
    {
        // Arrange
        var fileMock = new Mock<IFormFile>();
        fileMock.Setup(f => f.FileName).Returns("test.csv");
        fileMock.Setup(f => f.Length).Returns(100);
        fileMock.Setup(f => f.OpenReadStream()).Returns(new System.IO.MemoryStream());

        _mockImportService.Setup(x => x.ImportPatientsFromCsv(It.IsAny<System.IO.Stream>(), It.IsAny<bool>()))
            .ReturnsAsync(new Website.Models.ImportResult
            {
                SuccessCount = 0,
                ErrorCount = 0,
                Errors = new List<string>()
            });

        // Act
        var result = await _controller.PreviewPatients(fileMock.Object);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region ImportPatients Tests

    [Fact]
    public async Task ImportPatients_ReturnsRedirect_WhenFileIsNull()
    {
        // Act
        var result = await _controller.ImportPatients(null!);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion
}

