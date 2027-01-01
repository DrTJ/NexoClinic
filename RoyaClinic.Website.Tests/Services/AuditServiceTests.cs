using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Moq;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using System.Security.Claims;
using Xunit;

namespace RoyaClinic.Website.Tests.Services;

public class AuditServiceTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<IHttpContextAccessor> _mockHttpContextAccessor;
    private readonly AuditService _service;

    public AuditServiceTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockHttpContextAccessor = new Mock<IHttpContextAccessor>();
        _service = new AuditService(_context, _mockHttpContextAccessor.Object);
    }

    public void Dispose()
    {
        _context?.Dispose();
    }

    #region LogEntityChange Tests

    [Fact]
    public async Task LogEntityChange_CreatesAuditLogEntry()
    {
        // Arrange
        SetupAuthenticatedUser(1, "testuser");

        // Act
        await _service.LogEntityChange("Patient", "1", "Create", null, "{\"Name\":\"Test\"}", "Patients");

        // Assert
        var auditLog = await _context.AuditLogs.FirstOrDefaultAsync();
        auditLog.Should().NotBeNull();
        auditLog!.EntityType.Should().Be("Patient");
        auditLog.EntityId.Should().Be("1");
        auditLog.Action.Should().Be("Create");
        auditLog.NewValues.Should().Be("{\"Name\":\"Test\"}");
        auditLog.TableName.Should().Be("Patients");
        auditLog.UserId.Should().Be(1);
        auditLog.UserName.Should().Be("testuser");
    }

    [Fact]
    public async Task LogEntityChange_LogsUpdateWithOldAndNewValues()
    {
        // Arrange
        SetupAuthenticatedUser(1, "testuser");

        // Act
        await _service.LogEntityChange("Patient", "1", "Update", "{\"Name\":\"Old\"}", "{\"Name\":\"New\"}", "Patients");

        // Assert
        var auditLog = await _context.AuditLogs.FirstOrDefaultAsync();
        auditLog.Should().NotBeNull();
        auditLog!.Action.Should().Be("Update");
        auditLog.OldValues.Should().Be("{\"Name\":\"Old\"}");
        auditLog.NewValues.Should().Be("{\"Name\":\"New\"}");
    }

    [Fact]
    public async Task LogEntityChange_LogsDeleteWithOldValues()
    {
        // Arrange
        SetupAuthenticatedUser(1, "testuser");

        // Act
        await _service.LogEntityChange("Patient", "1", "Delete", "{\"Name\":\"Test\"}", null, "Patients");

        // Assert
        var auditLog = await _context.AuditLogs.FirstOrDefaultAsync();
        auditLog.Should().NotBeNull();
        auditLog!.Action.Should().Be("Delete");
        auditLog.OldValues.Should().Be("{\"Name\":\"Test\"}");
        auditLog.NewValues.Should().BeNull();
    }

    [Fact]
    public async Task LogEntityChange_CapturesIPAddress()
    {
        // Arrange
        var httpContext = SetupAuthenticatedUser(1, "testuser");
        httpContext.Request.Headers["X-Forwarded-For"] = "192.168.1.1";

        // Act
        await _service.LogEntityChange("Patient", "1", "Create", null, "{}", "Patients");

        // Assert
        var auditLog = await _context.AuditLogs.FirstOrDefaultAsync();
        auditLog.Should().NotBeNull();
        auditLog!.IPAddress.Should().Be("192.168.1.1");
    }

    [Fact]
    public async Task LogEntityChange_HandlesUnauthenticatedUser()
    {
        // Arrange
        var httpContext = new DefaultHttpContext();
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);

        // Act
        await _service.LogEntityChange("Patient", "1", "Create", null, "{}", "Patients");

        // Assert
        var auditLog = await _context.AuditLogs.FirstOrDefaultAsync();
        auditLog.Should().NotBeNull();
        auditLog!.UserId.Should().BeNull();
        auditLog.UserName.Should().BeNull();
    }

    #endregion

    #region LogCreate Tests

    [Fact]
    public async Task LogCreate_LogsPatientCreation()
    {
        // Arrange
        SetupAuthenticatedUser(1, "testuser");
        var patient = TestDataBuilder.CreatePatient();

        // Act
        await _service.LogCreate(patient);

        // Assert
        var auditLog = await _context.AuditLogs.FirstOrDefaultAsync();
        auditLog.Should().NotBeNull();
        auditLog!.EntityType.Should().Be("Patient");
        auditLog.Action.Should().Be("Create");
        auditLog.NewValues.Should().NotBeNull();
        auditLog.NewValues.Should().Contain("FirstName");
    }

    #endregion

    #region LogUpdate Tests

    [Fact]
    public async Task LogUpdate_LogsPatientUpdate()
    {
        // Arrange
        SetupAuthenticatedUser(1, "testuser");
        var oldPatient = TestDataBuilder.CreatePatient();
        var newPatient = TestDataBuilder.CreatePatient(p => p.FirstName = "Updated");

        // Act
        await _service.LogUpdate(oldPatient, newPatient);

        // Assert
        var auditLog = await _context.AuditLogs.FirstOrDefaultAsync();
        auditLog.Should().NotBeNull();
        auditLog!.Action.Should().Be("Update");
        auditLog.OldValues.Should().NotBeNull();
        auditLog.NewValues.Should().NotBeNull();
    }

    #endregion

    #region LogDelete Tests

    [Fact]
    public async Task LogDelete_LogsPatientDeletion()
    {
        // Arrange
        SetupAuthenticatedUser(1, "testuser");
        var patient = TestDataBuilder.CreatePatient();

        // Act
        await _service.LogDelete(patient);

        // Assert
        var auditLog = await _context.AuditLogs.FirstOrDefaultAsync();
        auditLog.Should().NotBeNull();
        auditLog!.Action.Should().Be("Delete");
        auditLog.OldValues.Should().NotBeNull();
        auditLog.NewValues.Should().BeNull();
    }

    #endregion

    #region QueryAuditLogs Tests

    [Fact]
    public async Task QueryAuditLogs_ReturnsAllLogs_WhenNoFilters()
    {
        // Arrange
        SetupAuthenticatedUser(1, "testuser");
        await _service.LogEntityChange("Patient", "1", "Create", null, "{}", "Patients");
        await _service.LogEntityChange("Appointment", "2", "Create", null, "{}", "Appointments");

        // Act
        var result = await _service.QueryAuditLogs();

        // Assert
        result.Items.Should().HaveCount(2);
        result.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task QueryAuditLogs_FiltersByEntityType()
    {
        // Arrange
        SetupAuthenticatedUser(1, "testuser");
        await _service.LogEntityChange("Patient", "1", "Create", null, "{}", "Patients");
        await _service.LogEntityChange("Appointment", "2", "Create", null, "{}", "Appointments");

        // Act
        var result = await _service.QueryAuditLogs(entityType: "Patient");

        // Assert
        result.Items.Should().HaveCount(1);
        result.Items[0].EntityType.Should().Be("Patient");
    }

    [Fact]
    public async Task QueryAuditLogs_FiltersByAction()
    {
        // Arrange
        SetupAuthenticatedUser(1, "testuser");
        await _service.LogEntityChange("Patient", "1", "Create", null, "{}", "Patients");
        await _service.LogEntityChange("Patient", "2", "Update", "{}", "{}", "Patients");

        // Act
        var result = await _service.QueryAuditLogs(action: "Create");

        // Assert
        result.Items.Should().HaveCount(1);
        result.Items[0].Action.Should().Be("Create");
    }

    [Fact]
    public async Task QueryAuditLogs_FiltersByUserId()
    {
        // Arrange
        SetupAuthenticatedUser(1, "user1");
        await _service.LogEntityChange("Patient", "1", "Create", null, "{}", "Patients");
        
        SetupAuthenticatedUser(2, "user2");
        await _service.LogEntityChange("Patient", "2", "Create", null, "{}", "Patients");

        // Act
        var result = await _service.QueryAuditLogs(userId: 1);

        // Assert
        result.Items.Should().HaveCount(1);
        result.Items[0].UserId.Should().Be(1);
    }

    [Fact]
    public async Task QueryAuditLogs_FiltersByDateRange()
    {
        // Arrange
        SetupAuthenticatedUser(1, "testuser");
        await _service.LogEntityChange("Patient", "1", "Create", null, "{}", "Patients");
        
        // Wait a bit to ensure different timestamps
        await Task.Delay(100);
        await _service.LogEntityChange("Patient", "2", "Create", null, "{}", "Patients");

        var allLogs = await _context.AuditLogs.ToListAsync();
        var startDate = allLogs[0].Timestamp;
        var endDate = allLogs[1].Timestamp;

        // Act
        var result = await _service.QueryAuditLogs(startDate: startDate, endDate: endDate);

        // Assert
        result.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task QueryAuditLogs_SupportsPagination()
    {
        // Arrange
        SetupAuthenticatedUser(1, "testuser");
        for (int i = 1; i <= 10; i++)
        {
            await _service.LogEntityChange("Patient", i.ToString(), "Create", null, "{}", "Patients");
        }

        // Act
        var result = await _service.QueryAuditLogs(page: 1, pageSize: 5);

        // Assert
        result.Items.Should().HaveCount(5);
        result.TotalCount.Should().Be(10);
    }

    #endregion

    #region GetEntityAuditTrail Tests

    [Fact]
    public async Task GetEntityAuditTrail_ReturnsAllLogsForEntity()
    {
        // Arrange
        SetupAuthenticatedUser(1, "testuser");
        await _service.LogEntityChange("Patient", "1", "Create", null, "{}", "Patients");
        await _service.LogEntityChange("Patient", "1", "Update", "{}", "{}", "Patients");
        await _service.LogEntityChange("Patient", "2", "Create", null, "{}", "Patients");

        // Act
        var result = await _service.GetEntityAuditTrail("Patient", "1");

        // Assert
        result.Should().HaveCount(2);
        result.All(r => r.EntityId == "1").Should().BeTrue();
    }

    #endregion

    #region ExportToCsv Tests

    [Fact]
    public void ExportToCsv_GeneratesValidCsv()
    {
        // Arrange
        var auditLogs = new List<AuditLog>
        {
            new AuditLog
            {
                Id = 1,
                EntityType = "Patient",
                EntityId = "1",
                Action = "Create",
                UserName = "testuser",
                Timestamp = DateTime.UtcNow,
                TableName = "Patients",
                IPAddress = "127.0.0.1"
            }
        };

        // Act
        var csv = _service.ExportToCsv(auditLogs);

        // Assert
        csv.Should().NotBeNullOrEmpty();
        csv.Should().Contain("EntityType");
        csv.Should().Contain("Patient");
        csv.Should().Contain("testuser");
    }

    [Fact]
    public void ExportToCsv_EscapesSpecialCharacters()
    {
        // Arrange
        var auditLogs = new List<AuditLog>
        {
            new AuditLog
            {
                Id = 1,
                EntityType = "Patient,Test",
                EntityId = "1",
                Action = "Create",
                UserName = "test\"user",
                Timestamp = DateTime.UtcNow,
                TableName = "Patients",
                IPAddress = "127.0.0.1"
            }
        };

        // Act
        var csv = _service.ExportToCsv(auditLogs);

        // Assert
        csv.Should().Contain("\"Patient,Test\"");
        csv.Should().Contain("\"test\"\"user\"");
    }

    #endregion

    #region GetAuditStatistics Tests

    [Fact]
    public async Task GetAuditStatistics_CalculatesCorrectStats()
    {
        // Arrange
        SetupAuthenticatedUser(1, "testuser");
        await _service.LogEntityChange("Patient", "1", "Create", null, "{}", "Patients");
        await _service.LogEntityChange("Patient", "2", "Create", null, "{}", "Patients");
        await _service.LogEntityChange("Patient", "1", "Update", "{}", "{}", "Patients");
        await _service.LogEntityChange("Patient", "1", "Delete", "{}", null, "Patients");

        // Act
        var stats = await _service.GetAuditStatistics(30);

        // Assert
        stats.TotalLogs.Should().Be(4);
        stats.CreateCount.Should().Be(2);
        stats.UpdateCount.Should().Be(1);
        stats.DeleteCount.Should().Be(1);
        stats.UniqueUsers.Should().Be(1);
        stats.MostActiveEntityType.Should().Be("Patient");
    }

    [Fact]
    public async Task GetAuditStatistics_RespectsDaysParameter()
    {
        // Arrange
        SetupAuthenticatedUser(1, "testuser");
        await _service.LogEntityChange("Patient", "1", "Create", null, "{}", "Patients");

        // Act
        var stats = await _service.GetAuditStatistics(1);

        // Assert
        stats.PeriodDays.Should().Be(1);
    }

    #endregion

    #region Helper Methods

    private HttpContext SetupAuthenticatedUser(int userId, string userName)
    {
        var httpContext = new DefaultHttpContext();
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Name, userName)
        };
        var identity = new ClaimsIdentity(claims, "Test");
        httpContext.User = new ClaimsPrincipal(identity);
        httpContext.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("127.0.0.1");
        
        _mockHttpContextAccessor.Setup(x => x.HttpContext).Returns(httpContext);
        
        return httpContext;
    }

    #endregion
}

