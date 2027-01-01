using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Moq;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Services;

public class ClinicBranchServiceTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<IHttpContextAccessor> _mockHttpContextAccessor;
    private readonly ClinicBranchService _service;

    public ClinicBranchServiceTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockHttpContextAccessor = new Mock<IHttpContextAccessor>();
        _service = new ClinicBranchService(_context, _mockHttpContextAccessor.Object);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region GetCurrentClinicBranchId Tests

    [Fact]
    public void GetCurrentClinicBranchId_ReturnsNull_WhenNoSessionOrCookie()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _service.GetCurrentClinicBranchId();

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void GetCurrentClinicBranchId_ReturnsSessionValue_WhenSet()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.Session = new MockHttpSession();
        httpContext.Session.SetInt32("CurrentClinicBranchId", 5);
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _service.GetCurrentClinicBranchId();

        // Assert
        result.Should().Be(5);
    }

    [Fact]
    public void GetCurrentClinicBranchId_ReturnsCookieValue_WhenSessionNotSet()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.Session = new MockHttpSession();
        httpContext.Request.Cookies.Append("CurrentClinicBranchId", "7");
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = _service.GetCurrentClinicBranchId();

        // Assert
        result.Should().Be(7);
        httpContext.Session.GetInt32("CurrentClinicBranchId").Should().Be(7);
    }

    [Fact]
    public void GetCurrentClinicBranchId_ReturnsNull_WhenHttpContextIsNull()
    {
        // Arrange
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns((HttpContext?)null);

        // Act
        var result = _service.GetCurrentClinicBranchId();

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region SetCurrentClinicBranchId Tests

    [Fact]
    public async Task SetCurrentClinicBranchId_ReturnsFalse_WhenBranchNotFound()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.Session = new MockHttpSession();
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = await _service.SetCurrentClinicBranchId(999);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task SetCurrentClinicBranchId_ReturnsFalse_WhenBranchIsDeleted()
    {
        // Arrange
        var branch = TestDataBuilder.CreateClinicBranch(b => b.ClinicBranchId = 2);
        branch.IsDeleted = true;
        _context.ClinicBranches.Add(branch);
        await _context.SaveChangesAsync();

        var httpContext = new DefaultHttpContext();
        httpContext.Session = new MockHttpSession();
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = await _service.SetCurrentClinicBranchId(2);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task SetCurrentClinicBranchId_SetsSessionAndCookie_WhenBranchExists()
    {
        // Arrange
        var branch = TestDataBuilder.CreateClinicBranch(b => b.ClinicBranchId = 3);
        branch.IsDeleted = false;
        _context.ClinicBranches.Add(branch);
        await _context.SaveChangesAsync();

        var httpContext = new DefaultHttpContext();
        httpContext.Session = new MockHttpSession();
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = await _service.SetCurrentClinicBranchId(3);

        // Assert
        result.Should().BeTrue();
        httpContext.Session.GetInt32("CurrentClinicBranchId").Should().Be(3);
    }

    #endregion

    #region GetUserAccessibleClinicBranches Tests

    [Fact]
    public async Task GetUserAccessibleClinicBranches_ReturnsOnlyActiveBranches()
    {
        // Arrange
        var activeBranch = TestDataBuilder.CreateClinicBranch(b => b.ClinicBranchId = 2);
        activeBranch.IsDeleted = false;
        
        var deletedBranch = TestDataBuilder.CreateClinicBranch(b => b.ClinicBranchId = 3);
        deletedBranch.IsDeleted = true;
        
        _context.ClinicBranches.Add(activeBranch);
        _context.ClinicBranches.Add(deletedBranch);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetUserAccessibleClinicBranches();

        // Assert
        result.Should().HaveCountGreaterThan(0);
        result.All(b => !b.IsDeleted).Should().BeTrue();
    }

    [Fact]
    public async Task GetUserAccessibleClinicBranches_OrdersByBranchTitle()
    {
        // Arrange
        var branch1 = TestDataBuilder.CreateClinicBranch(b => 
        {
            b.ClinicBranchId = 2;
            b.BranchTitle = "Z Branch";
        });
        var branch2 = TestDataBuilder.CreateClinicBranch(b => 
        {
            b.ClinicBranchId = 3;
            b.BranchTitle = "A Branch";
        });
        
        _context.ClinicBranches.Add(branch1);
        _context.ClinicBranches.Add(branch2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.GetUserAccessibleClinicBranches();

        // Assert
        result.Should().NotBeEmpty();
        var branchTitles = result.Select(b => b.BranchTitle).ToList();
        branchTitles.Should().BeInAscendingOrder();
    }

    #endregion

    #region GetCurrentClinicBranch Tests

    [Fact]
    public async Task GetCurrentClinicBranch_ReturnsNull_WhenNoBranchSelected()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = await _service.GetCurrentClinicBranch();

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetCurrentClinicBranch_ReturnsBranch_WhenSelected()
    {
        // Arrange
        var branch = TestDataBuilder.CreateClinicBranch(b => b.ClinicBranchId = 2);
        _context.ClinicBranches.Add(branch);
        await _context.SaveChangesAsync();

        var httpContext = new DefaultHttpContext();
        httpContext.Session = new MockHttpSession();
        httpContext.Session.SetInt32("CurrentClinicBranchId", 2);
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        var result = await _service.GetCurrentClinicBranch();

        // Assert
        result.Should().NotBeNull();
        result!.ClinicBranchId.Should().Be(2);
    }

    #endregion

    #region ApplyClinicBranchFilter Tests

    [Fact]
    public void ApplyClinicBranchFilter_Appointments_FiltersByBranchId()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.Session = new MockHttpSession();
        httpContext.Session.SetInt32("CurrentClinicBranchId", 2);
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        var appointment1 = TestDataBuilder.CreateAppointment(a => a.ClinicBranchId = 2);
        var appointment2 = TestDataBuilder.CreateAppointment(a => 
        {
            a.AppointmentId = 2;
            a.ClinicBranchId = 3;
        });
        
        _context.Appointments.Add(appointment1);
        _context.Appointments.Add(appointment2);
        _context.SaveChanges();

        var query = _context.Appointments.AsQueryable();

        // Act
        var filtered = _service.ApplyClinicBranchFilter(query);

        // Assert
        filtered.Should().HaveCount(1);
        filtered.First().ClinicBranchId.Should().Be(2);
    }

    [Fact]
    public void ApplyClinicBranchFilter_Visits_FiltersByBranchId()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.Session = new MockHttpSession();
        httpContext.Session.SetInt32("CurrentClinicBranchId", 2);
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        var visit1 = TestDataBuilder.CreateVisit(v => v.ClinicBranchId = 2);
        var visit2 = TestDataBuilder.CreateVisit(v => 
        {
            v.VisitId = 2;
            v.ClinicBranchId = 3;
        });
        
        _context.Visits.Add(visit1);
        _context.Visits.Add(visit2);
        _context.SaveChanges();

        var query = _context.Visits.AsQueryable();

        // Act
        var filtered = _service.ApplyClinicBranchFilter(query);

        // Assert
        filtered.Should().HaveCount(1);
        filtered.First().ClinicBranchId.Should().Be(2);
    }

    [Fact]
    public void ApplyClinicBranchFilter_Bills_FiltersByBranchId()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.Session = new MockHttpSession();
        httpContext.Session.SetInt32("CurrentClinicBranchId", 2);
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        var bill1 = TestDataBuilder.CreateBill(b => b.ClinicBranchId = 2);
        var bill2 = TestDataBuilder.CreateBill(b => 
        {
            b.Id = 2;
            b.ClinicBranchId = 3;
        });
        
        _context.Bills.Add(bill1);
        _context.Bills.Add(bill2);
        _context.SaveChanges();

        var query = _context.Bills.AsQueryable();

        // Act
        var filtered = _service.ApplyClinicBranchFilter(query);

        // Assert
        filtered.Should().HaveCount(1);
        filtered.First().ClinicBranchId.Should().Be(2);
    }

    [Fact]
    public void ApplyClinicBranchFilter_UsesProvidedBranchId_WhenSpecified()
    {
        // Arrange
        var appointment1 = TestDataBuilder.CreateAppointment(a => a.ClinicBranchId = 2);
        var appointment2 = TestDataBuilder.CreateAppointment(a => 
        {
            a.AppointmentId = 2;
            a.ClinicBranchId = 3;
        });
        
        _context.Appointments.Add(appointment1);
        _context.Appointments.Add(appointment2);
        _context.SaveChanges();

        var query = _context.Appointments.AsQueryable();

        // Act
        var filtered = _service.ApplyClinicBranchFilter(query, clinicBranchId: 3);

        // Assert
        filtered.Should().HaveCount(1);
        filtered.First().ClinicBranchId.Should().Be(3);
    }

    #endregion

    #region UserHasAccessToBranch Tests

    [Fact]
    public async Task UserHasAccessToBranch_ReturnsTrue_WhenBranchIsAccessible()
    {
        // Arrange
        var branch = TestDataBuilder.CreateClinicBranch(b => b.ClinicBranchId = 2);
        branch.IsDeleted = false;
        _context.ClinicBranches.Add(branch);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.UserHasAccessToBranch(2);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task UserHasAccessToBranch_ReturnsFalse_WhenBranchIsDeleted()
    {
        // Arrange
        var branch = TestDataBuilder.CreateClinicBranch(b => b.ClinicBranchId = 2);
        branch.IsDeleted = true;
        _context.ClinicBranches.Add(branch);
        await _context.SaveChangesAsync();

        // Act
        var result = await _service.UserHasAccessToBranch(2);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region GetClinicBranchStatistics Tests

    [Fact]
    public async Task GetClinicBranchStatistics_CalculatesCorrectStats()
    {
        // Arrange
        var branch = TestDataBuilder.CreateClinicBranch(b => b.ClinicBranchId = 2);
        _context.ClinicBranches.Add(branch);
        
        var appointment = TestDataBuilder.CreateAppointment(a => 
        {
            a.ClinicBranchId = 2;
            a.StartTime = DateTime.UtcNow;
        });
        _context.Appointments.Add(appointment);
        
        var visit = TestDataBuilder.CreateVisit(v => 
        {
            v.ClinicBranchId = 2;
            v.VisitDateTime = DateTime.UtcNow;
        });
        _context.Visits.Add(visit);
        
        var bill = TestDataBuilder.CreateBill(b => 
        {
            b.ClinicBranchId = 2;
            b.CreatedAt = DateTime.UtcNow;
            b.TotalCost = 100000m;
        });
        _context.Bills.Add(bill);
        
        await _context.SaveChangesAsync();

        // Act
        var stats = await _service.GetClinicBranchStatistics(2);

        // Assert
        stats.ClinicBranchId.Should().Be(2);
        stats.AppointmentsCount.Should().BeGreaterThan(0);
        stats.VisitsCount.Should().BeGreaterThan(0);
        stats.BillsCount.Should().BeGreaterThan(0);
        stats.MonthlyRevenue.Should().BeGreaterThan(0);
    }

    #endregion

    #region ClearClinicBranchSelection Tests

    [Fact]
    public void ClearClinicBranchSelection_RemovesSessionAndCookie()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        httpContext.Session = new MockHttpSession();
        httpContext.Session.SetInt32("CurrentClinicBranchId", 2);
        httpContext.Request.Cookies.Append("CurrentClinicBranchId", "2");
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        _service.ClearClinicBranchSelection();

        // Assert
        httpContext.Session.GetInt32("CurrentClinicBranchId").Should().BeNull();
    }

    #endregion

    #region Helper Classes

    private class MockHttpSession : ISession
    {
        private readonly Dictionary<string, byte[]> _store = new();

        public bool IsAvailable => true;
        public string Id => Guid.NewGuid().ToString();
        public IEnumerable<string> Keys => _store.Keys;

        public void Clear() => _store.Clear();
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task LoadAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public void Remove(string key) => _store.Remove(key);

        public void Set(string key, byte[] value) => _store[key] = value;

        public bool TryGetValue(string key, out byte[]? value) => _store.TryGetValue(key, out value);
    }

    #endregion
}

