using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class ClinicBranchControllerTests
{
    private readonly Mock<ClinicBranchService> _mockClinicBranchService;
    private readonly ClinicBranchController _controller;

    public ClinicBranchControllerTests()
    {
        _mockClinicBranchService = new Mock<ClinicBranchService>(
            Mock.Of<ClinicDataContext>(),
            Mock.Of<IHttpContextAccessor>());
        _controller = new ClinicBranchController(_mockClinicBranchService.Object);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    #region SwitchBranch Tests

    [Fact]
    public async Task SwitchBranch_ReturnsRedirect_WhenUserHasAccess()
    {
        // Arrange
        _mockClinicBranchService.Setup(x => x.UserHasAccessToBranch(It.IsAny<int>()))
            .ReturnsAsync(true);
        _mockClinicBranchService.Setup(x => x.SetCurrentClinicBranchId(It.IsAny<int>()))
            .ReturnsAsync(true);
        _mockClinicBranchService.Setup(x => x.GetCurrentClinicBranch())
            .ReturnsAsync(new DAL.Models.ClinicBranch
            {
                ClinicBranchId = 1,
                BranchTitle = "Test Branch"
            });

        // Act
        var result = await _controller.SwitchBranch(1);

        // Assert
        result.Should().BeOfType<RedirectResult>();
    }

    [Fact]
    public async Task SwitchBranch_ReturnsRedirect_WhenUserDoesNotHaveAccess()
    {
        // Arrange
        _mockClinicBranchService.Setup(x => x.UserHasAccessToBranch(It.IsAny<int>()))
            .ReturnsAsync(false);

        // Act
        var result = await _controller.SwitchBranch(1);

        // Assert
        result.Should().BeOfType<RedirectResult>();
    }

    #endregion

    #region ClearBranch Tests

    [Fact]
    public void ClearBranch_ReturnsRedirect()
    {
        // Act
        var result = _controller.ClearBranch();

        // Assert
        result.Should().BeOfType<RedirectResult>();
    }

    #endregion

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsView_WithBranches()
    {
        // Arrange
        _mockClinicBranchService.Setup(x => x.GetUserAccessibleClinicBranches())
            .ReturnsAsync(new List<DAL.Models.ClinicBranch>());
        _mockClinicBranchService.Setup(x => x.GetCurrentClinicBranch())
            .ReturnsAsync((DAL.Models.ClinicBranch?)null);

        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region GetStatistics Tests

    [Fact]
    public async Task GetStatistics_ReturnsJson_WhenUserHasAccess()
    {
        // Arrange
        _mockClinicBranchService.Setup(x => x.UserHasAccessToBranch(It.IsAny<int>()))
            .ReturnsAsync(true);
        _mockClinicBranchService.Setup(x => x.GetClinicBranchStatistics(It.IsAny<int>()))
            .ReturnsAsync(new Dictionary<string, object>());

        // Act
        var result = await _controller.GetStatistics(1);

        // Assert
        result.Should().BeOfType<JsonResult>();
    }

    [Fact]
    public async Task GetStatistics_ReturnsUnauthorized_WhenUserDoesNotHaveAccess()
    {
        // Arrange
        _mockClinicBranchService.Setup(x => x.UserHasAccessToBranch(It.IsAny<int>()))
            .ReturnsAsync(false);

        // Act
        var result = await _controller.GetStatistics(1);

        // Assert
        result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    #endregion
}

