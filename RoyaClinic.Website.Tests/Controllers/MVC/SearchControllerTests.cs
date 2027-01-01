using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class SearchControllerTests
{
    private readonly Mock<SearchService> _mockSearchService;
    private readonly SearchController _controller;

    public SearchControllerTests()
    {
        _mockSearchService = new Mock<SearchService>(Mock.Of<ClinicDataContext>());
        _controller = new SearchController(_mockSearchService.Object);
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

    #region GlobalSearch Tests

    [Fact]
    public async Task GlobalSearch_ReturnsJson_WhenQueryIsValid()
    {
        // Arrange
        _mockSearchService.Setup(x => x.GlobalSearch(It.IsAny<string>(), It.IsAny<List<string>>(), It.IsAny<int>()))
            .ReturnsAsync(new Website.Models.SearchResults
            {
                Query = "test",
                Results = new List<Website.Models.SearchResult>(),
                TotalResults = 0
            });

        // Act
        var result = await _controller.GlobalSearch("test");

        // Assert
        result.Should().BeOfType<JsonResult>();
    }

    [Fact]
    public async Task GlobalSearch_ReturnsJson_WhenQueryIsEmpty()
    {
        // Act
        var result = await _controller.GlobalSearch("");

        // Assert
        result.Should().BeOfType<JsonResult>();
    }

    #endregion

    #region Results Tests

    [Fact]
    public async Task Results_ReturnsView_WhenQueryIsValid()
    {
        // Arrange
        _mockSearchService.Setup(x => x.GlobalSearch(It.IsAny<string>(), It.IsAny<List<string>>(), It.IsAny<int>()))
            .ReturnsAsync(new Website.Models.SearchResults
            {
                Query = "test",
                Results = new List<Website.Models.SearchResult>(),
                TotalResults = 0
            });

        // Act
        var result = await _controller.Results("test");

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Results_ReturnsRedirect_WhenQueryIsEmpty()
    {
        // Act
        var result = await _controller.Results("");

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion
}

