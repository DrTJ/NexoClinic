using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Services;

public class SearchServiceTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly SearchService _service;

    public SearchServiceTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _service = new SearchService(_context);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region GlobalSearch Tests

    [Fact]
    public async Task GlobalSearch_ReturnsResults_WhenQueryMatches()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => 
        {
            p.FirstName = "John";
            p.LastName = "Doe";
        });
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GlobalSearch("John");

        // Assert
        result.Should().NotBeNull();
        result.Results.Should().ContainKey("Patient");
        result.Results["Patient"].Should().NotBeEmpty();
    }

    [Fact]
    public async Task GlobalSearch_ReturnsEmpty_WhenQueryIsEmpty()
    {
        // Act
        var result = await _service.GlobalSearch("");

        // Assert
        result.Should().NotBeNull();
        result.Results.Should().BeEmpty();
    }

    [Fact]
    public async Task GlobalSearch_SearchesMultipleEntityTypes()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient(p => p.FirstName = "Test");
        var service = TestDataBuilder.CreateService(s => s.Name = "Test Service");
        
        _context.Patients.Add(patient);
        _context.Services.Add(service);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GlobalSearch("Test");

        // Assert
        result.Results.Should().ContainKey("Patient");
        result.Results.Should().ContainKey("Service");
    }

    #endregion

    #region AdvancedFilter Tests

    [Fact]
    public async Task AdvancedFilter_FiltersPatients()
    {
        // Arrange
        var patient1 = TestDataBuilder.CreatePatient(p => p.FirstName = "John");
        var patient2 = TestDataBuilder.CreatePatient(p => 
        {
            p.PatientId = 2;
            p.FirstName = "Jane";
        });
        
        _context.Patients.Add(patient1);
        _context.Patients.Add(patient2);
        await _context.SaveChangesAsync();

        var filters = new Dictionary<string, object>
        {
            { "FirstName", "John" }
        };

        // Act
        var result = await _service.AdvancedFilter("patient", filters);

        // Assert
        result.Should().NotBeNull();
        result.EntityType.Should().Be("Patient");
        result.TotalCount.Should().Be(1);
    }

    [Fact]
    public async Task AdvancedFilter_SupportsPagination()
    {
        // Arrange
        for (int i = 1; i <= 10; i++)
        {
            var patient = TestDataBuilder.CreatePatient(p => p.PatientId = i);
            _context.Patients.Add(patient);
        }
        await _context.SaveChangesAsync();

        var filters = new Dictionary<string, object>();

        // Act
        var result = await _service.AdvancedFilter("patient", filters, page: 1, pageSize: 5);

        // Assert
        result.TotalCount.Should().Be(10);
        result.PageSize.Should().Be(5);
        result.TotalPages.Should().Be(2);
    }

    #endregion

    #region SaveFilter Tests

    [Fact]
    public async Task SaveFilter_SavesFilter()
    {
        // Arrange
        var filters = new Dictionary<string, object>
        {
            { "FirstName", "John" }
        };

        // Act
        var result = await _service.SaveFilter("Test Filter", "Patient", filters, 1);

        // Assert
        result.Should().BeGreaterThan(0);
        var savedFilter = await _context.SavedSearchFilters.FindAsync(result);
        savedFilter.Should().NotBeNull();
        savedFilter!.FilterName.Should().Be("Test Filter");
    }

    #endregion

    #region LoadSavedFilters Tests

    [Fact]
    public async Task LoadSavedFilters_ReturnsFiltersForUser()
    {
        // Arrange
        var filter = new SavedSearchFilter
        {
            FilterName = "Test Filter",
            EntityType = "Patient",
            FilterCriteria = "{}",
            CreatedBy = 1,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        _context.SavedSearchFilters.Add(filter);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.LoadSavedFilters(1);

        // Assert
        result.Should().NotBeEmpty();
        result[0].FilterName.Should().Be("Test Filter");
    }

    #endregion

    #region DeleteSavedFilter Tests

    [Fact]
    public async Task DeleteSavedFilter_DeletesFilter()
    {
        // Arrange
        var filter = new SavedSearchFilter
        {
            FilterName = "Test Filter",
            EntityType = "Patient",
            FilterCriteria = "{}",
            CreatedBy = 1,
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        _context.SavedSearchFilters.Add(filter);
        await _context.SaveChangesAsync();

        // Act
        await _service.DeleteSavedFilter(filter.SavedSearchFilterId, 1);

        // Assert
        var deletedFilter = await _context.SavedSearchFilters.FindAsync(filter.SavedSearchFilterId);
        deletedFilter!.IsActive.Should().BeFalse();
    }

    #endregion
}

