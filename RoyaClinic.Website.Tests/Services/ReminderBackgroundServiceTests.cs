using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moq;
using RoyaClinic.Website.Services;
using Xunit;

namespace RoyaClinic.Website.Tests.Services;

public class ReminderBackgroundServiceTests
{
    private readonly Mock<ILogger<ReminderBackgroundService>> _mockLogger;
    private readonly Mock<IServiceProvider> _mockServiceProvider;
    private readonly ReminderBackgroundService _service;

    public ReminderBackgroundServiceTests()
    {
        _mockLogger = new Mock<ILogger<ReminderBackgroundService>>();
        _mockServiceProvider = new Mock<IServiceProvider>();
        _service = new ReminderBackgroundService(_mockLogger.Object, _mockServiceProvider.Object);
    }

    #region StartAsync Tests

    [Fact]
    public async Task StartAsync_StartsService()
    {
        // Act
        await _service.StartAsync(CancellationToken.None);

        // Assert
        // Service should start without throwing
        await _service.StopAsync(CancellationToken.None);
    }

    #endregion

    #region StopAsync Tests

    [Fact]
    public async Task StopAsync_StopsService()
    {
        // Arrange
        await _service.StartAsync(CancellationToken.None);

        // Act
        await _service.StopAsync(CancellationToken.None);

        // Assert
        // Service should stop without throwing
    }

    #endregion

    #region Dispose Tests

    [Fact]
    public void Dispose_DisposesService()
    {
        // Act
        _service.Dispose();

        // Assert
        // Service should dispose without throwing
    }

    #endregion
}

