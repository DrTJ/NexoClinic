using FluentAssertions;
using RoyaClinic.Website.Helpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Helpers;

public class DateTimeExtensionsTests
{
    [Fact]
    public void ToDateOnly_ConvertsDateTimeToDateOnly()
    {
        // Arrange
        var dateTime = new DateTime(2024, 3, 15, 14, 30, 45);

        // Act
        var result = dateTime.ToDateOnly();

        // Assert
        result.Year.Should().Be(2024);
        result.Month.Should().Be(3);
        result.Day.Should().Be(15);
    }

    [Fact]
    public void ToDateOnly_PreservesDatePartOnly()
    {
        // Arrange
        var dateTime = new DateTime(2024, 12, 31, 23, 59, 59);

        // Act
        var result = dateTime.ToDateOnly();

        // Assert
        result.Should().Be(new DateOnly(2024, 12, 31));
    }

    [Fact]
    public void ToDateOnly_HandlesMinDateTime()
    {
        // Arrange
        var dateTime = DateTime.MinValue;

        // Act
        var result = dateTime.ToDateOnly();

        // Assert
        result.Should().Be(DateOnly.FromDateTime(DateTime.MinValue));
    }

    [Fact]
    public void ToDateOnly_HandlesMaxDateTime()
    {
        // Arrange
        var dateTime = DateTime.MaxValue;

        // Act
        var result = dateTime.ToDateOnly();

        // Assert
        result.Should().Be(DateOnly.FromDateTime(DateTime.MaxValue));
    }

    [Fact]
    public void ToTimeOnly_ConvertsDateTimeToTimeOnly()
    {
        // Arrange
        var dateTime = new DateTime(2024, 3, 15, 14, 30, 45);

        // Act
        var result = dateTime.ToTimeOnly();

        // Assert
        result.Hour.Should().Be(14);
        result.Minute.Should().Be(30);
        result.Second.Should().Be(45);
    }

    [Fact]
    public void ToTimeOnly_PreservesTimePartOnly()
    {
        // Arrange
        var dateTime = new DateTime(2024, 12, 31, 23, 59, 59);

        // Act
        var result = dateTime.ToTimeOnly();

        // Assert
        result.Should().Be(new TimeOnly(23, 59, 59));
    }

    [Fact]
    public void ToTimeOnly_HandlesMidnight()
    {
        // Arrange
        var dateTime = new DateTime(2024, 1, 1, 0, 0, 0);

        // Act
        var result = dateTime.ToTimeOnly();

        // Assert
        result.Should().Be(new TimeOnly(0, 0, 0));
    }

    [Fact]
    public void ToTimeOnly_HandlesEndOfDay()
    {
        // Arrange
        var dateTime = new DateTime(2024, 1, 1, 23, 59, 59);

        // Act
        var result = dateTime.ToTimeOnly();

        // Assert
        result.Should().Be(new TimeOnly(23, 59, 59));
    }

    [Fact]
    public void ToTimeOnly_HandlesMilliseconds()
    {
        // Arrange
        var dateTime = new DateTime(2024, 3, 15, 14, 30, 45, 123);

        // Act
        var result = dateTime.ToTimeOnly();

        // Assert
        result.Hour.Should().Be(14);
        result.Minute.Should().Be(30);
        result.Second.Should().Be(45);
        result.Millisecond.Should().Be(123);
    }
}

