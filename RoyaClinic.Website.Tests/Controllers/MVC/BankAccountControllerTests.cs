using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Controllers;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Controllers.MVC;

public class BankAccountControllerTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly BankAccountController _controller;

    public BankAccountControllerTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _controller = new BankAccountController(_context);
        ControllerTestHelpers.SetupControllerContext(_controller);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region Index Tests

    [Fact]
    public async Task Index_ReturnsViewWithBankAccounts()
    {
        // Arrange
        var bankAccount = new BankAccount
        {
            Id = 1,
            BankAccountTitle = "Test Account",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.BankAccounts.Add(bankAccount);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Index();

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion

    #region Details Tests

    [Fact]
    public async Task Details_ReturnsView_WhenBankAccountExists()
    {
        // Arrange
        var bankAccount = new BankAccount
        {
            Id = 1,
            BankAccountTitle = "Test Account",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.BankAccounts.Add(bankAccount);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Details(bankAccount.Id);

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
        var bankAccount = new BankAccount
        {
            Id = 0, // New account
            BankAccountTitle = "New Account",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };

        // Act
        var result = await _controller.Create(bankAccount);

        // Assert
        result.Should().BeOfType<RedirectToActionResult>();
    }

    #endregion

    #region Edit Tests

    [Fact]
    public async Task Edit_GET_ReturnsView_WhenBankAccountExists()
    {
        // Arrange
        var bankAccount = new BankAccount
        {
            Id = 1,
            BankAccountTitle = "Test Account",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = 1
        };
        _context.BankAccounts.Add(bankAccount);
        await _context.SaveChangesAsync();

        // Act
        var result = await _controller.Edit(bankAccount.Id);

        // Assert
        result.Should().BeOfType<ViewResult>();
    }

    #endregion
}

