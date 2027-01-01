using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class GenderControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly GenderController _controller;

    public GenderControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _controller = new GenderController(_context);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithGenders()
    {
        // Arrange
        var gender = TestDataBuilder.CreateGender();
        _context.Genders.Add(gender);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenGenderExists()
    {
        // Arrange
        var gender = TestDataBuilder.CreateGender();
        _context.Genders.Add(gender);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Details(gender.GenderId);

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
        var gender = TestDataBuilder.CreateGender(g =>
        {
            g.GenderId = 0; // New gender
        });

        // Act
        var result = await _controller.Create(gender);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Edit Tests

    [Fact]
    public async Task Edit_GET_ReturnsView_WhenGenderExists()
    {
        // Arrange
        var gender = TestDataBuilder.CreateGender();
        _context.Genders.Add(gender);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Edit(gender.GenderId);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    [Fact]
    public async Task Edit_POST_ReturnsRedirect_WhenModelIsValid()
    {
        // Arrange
        var gender = TestDataBuilder.CreateGender();
        _context.Genders.Add(gender);
        await _context.SaveChangesAsync();

        gender.GenderName = "Updated Gender";

        // Act
        var result = await _controller.Edit(gender.GenderId, gender);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Delete Tests

    [Fact]
    public async Task Delete_POST_ReturnsRedirect_WhenGenderHasNoPatients()
    {
        // Arrange
        var gender = TestDataBuilder.CreateGender();
        _context.Genders.Add(gender);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Delete(gender.GenderId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    [Fact]
    public async Task Delete_POST_ReturnsRedirect_WhenGenderHasPatients()
    {
        // Arrange
        var gender = TestDataBuilder.CreateGender();
        var patient = TestDataBuilder.CreatePatient(p => p.GenderId = gender.GenderId);
        _context.Genders.Add(gender);
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Delete(gender.GenderId);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
        // Should have error message in TempData
    }

    #endregion
}

