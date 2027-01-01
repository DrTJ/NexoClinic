using FluentAssertions;
using RoyaClinic.Website.Helpers;
using System.Reflection;
using Xunit;

namespace RoyaClinic.Website.Tests.Helpers;

public class EmployeePositionsTests
{
    [Fact]
    public void Doctor_2_Constant_HasCorrectValue()
    {
        // Arrange & Act
        var doctorValue = EmployeePositions.Doctor_2;

        // Assert
        doctorValue.Should().Be(2);
    }

    [Fact]
    public void GetName_ReturnsDefaultValue_WhenPositionIdIsNull()
    {
        // Arrange
        int? positionId = null;
        var defaultValue = "Default Position";

        // Act
        var result = GetNameUsingReflection(positionId, defaultValue);

        // Assert
        result.Should().Be(defaultValue);
    }

    [Fact]
    public void GetName_ReturnsDefaultValue_WhenPositionIdIsProvided()
    {
        // Arrange
        int? positionId = 2;
        var defaultValue = "Doctor";

        // Act
        var result = GetNameUsingReflection(positionId, defaultValue);

        // Assert
        result.Should().Be(defaultValue);
    }

    [Fact]
    public void GetName_ReturnsDefaultValue_ForAnyPositionId()
    {
        // Arrange
        int? positionId = 99;
        var defaultValue = "Custom Position";

        // Act
        var result = GetNameUsingReflection(positionId, defaultValue);

        // Assert
        result.Should().Be(defaultValue);
    }

    [Fact]
    public void GetName_ReturnsEmptyString_WhenDefaultValueIsEmpty()
    {
        // Arrange
        int? positionId = 2;
        var defaultValue = string.Empty;

        // Act
        var result = GetNameUsingReflection(positionId, defaultValue);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void GetName_HandlesNullDefaultValue()
    {
        // Arrange
        int? positionId = 2;
        string? defaultValue = null;

        // Act
        var result = GetNameUsingReflection(positionId, defaultValue);

        // Assert
        result.Should().BeNull();
    }

    // Helper method to call the internal GetName method using reflection
    private static string? GetNameUsingReflection(int? positionId, string? defaultValue)
    {
        var method = typeof(EmployeePositions).GetMethod(
            "GetName",
            BindingFlags.NonPublic | BindingFlags.Static);

        if (method == null)
        {
            throw new InvalidOperationException("GetName method not found");
        }

        return method.Invoke(null, new object?[] { positionId, defaultValue }) as string;
    }
}

