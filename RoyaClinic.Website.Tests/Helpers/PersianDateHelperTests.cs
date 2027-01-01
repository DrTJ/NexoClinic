using FluentAssertions;
using RoyaClinic.Website.Helpers;
using Xunit;

namespace RoyaClinic.Website.Tests.Helpers;

public class PersianDateHelperTests
{
    #region ConvertPersianToEnglishNumbers Tests

    [Fact]
    public void ConvertPersianToEnglishNumbers_ConvertsAllPersianDigits()
    {
        // Arrange
        var persianInput = "۰۱۲۳۴۵۶۷۸۹";

        // Act
        var result = PersianDateHelper.ConvertPersianToEnglishNumbers(persianInput);

        // Assert
        result.Should().Be("0123456789");
    }

    [Fact]
    public void ConvertPersianToEnglishNumbers_PreservesNonNumericCharacters()
    {
        // Arrange
        var persianInput = "۱۴۰۳/۰۳/۱۵";

        // Act
        var result = PersianDateHelper.ConvertPersianToEnglishNumbers(persianInput);

        // Assert
        result.Should().Be("1403/03/15");
    }

    [Fact]
    public void ConvertPersianToEnglishNumbers_HandlesMixedPersianAndEnglish()
    {
        // Arrange
        var mixedInput = "۱۴۰۳/03/۱۵";

        // Act
        var result = PersianDateHelper.ConvertPersianToEnglishNumbers(mixedInput);

        // Assert
        result.Should().Be("1403/03/15");
    }

    [Fact]
    public void ConvertPersianToEnglishNumbers_ReturnsNull_WhenInputIsNull()
    {
        // Arrange
        string? input = null;

        // Act
        var result = PersianDateHelper.ConvertPersianToEnglishNumbers(input);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void ConvertPersianToEnglishNumbers_ReturnsEmptyString_WhenInputIsEmpty()
    {
        // Arrange
        var input = string.Empty;

        // Act
        var result = PersianDateHelper.ConvertPersianToEnglishNumbers(input);

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void ConvertPersianToEnglishNumbers_ReturnsWhitespace_WhenInputIsWhitespace()
    {
        // Arrange
        var input = "   ";

        // Act
        var result = PersianDateHelper.ConvertPersianToEnglishNumbers(input);

        // Assert
        result.Should().Be("   ");
    }

    [Fact]
    public void ConvertPersianToEnglishNumbers_HandlesTextWithNoPersianDigits()
    {
        // Arrange
        var input = "Hello World 123";

        // Act
        var result = PersianDateHelper.ConvertPersianToEnglishNumbers(input);

        // Assert
        result.Should().Be("Hello World 123");
    }

    #endregion

    #region ContainsPersianNumerals Tests

    [Fact]
    public void ContainsPersianNumerals_ReturnsTrue_WhenStringContainsPersianDigits()
    {
        // Arrange
        var input = "۱۴۰۳/۰۳/۱۵";

        // Act
        var result = PersianDateHelper.ContainsPersianNumerals(input);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void ContainsPersianNumerals_ReturnsFalse_WhenStringHasNoPersianDigits()
    {
        // Arrange
        var input = "1403/03/15";

        // Act
        var result = PersianDateHelper.ContainsPersianNumerals(input);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void ContainsPersianNumerals_ReturnsFalse_WhenInputIsNull()
    {
        // Arrange
        string? input = null;

        // Act
        var result = PersianDateHelper.ContainsPersianNumerals(input);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void ContainsPersianNumerals_ReturnsFalse_WhenInputIsEmpty()
    {
        // Arrange
        var input = string.Empty;

        // Act
        var result = PersianDateHelper.ContainsPersianNumerals(input);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void ContainsPersianNumerals_ReturnsFalse_WhenInputIsWhitespace()
    {
        // Arrange
        var input = "   ";

        // Act
        var result = PersianDateHelper.ContainsPersianNumerals(input);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region IsPersianDate Tests

    [Fact]
    public void IsPersianDate_ReturnsTrue_ForValidPersianDateWithSlash()
    {
        // Arrange
        var persianDate = "1403/03/15";

        // Act
        var result = PersianDateHelper.IsPersianDate(persianDate);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsPersianDate_ReturnsTrue_ForValidPersianDateWithDash()
    {
        // Arrange
        var persianDate = "1403-03-15";

        // Act
        var result = PersianDateHelper.IsPersianDate(persianDate);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsPersianDate_ReturnsTrue_ForPersianDateWithPersianNumerals()
    {
        // Arrange
        var persianDate = "۱۴۰۳/۰۳/۱۵";

        // Act
        var result = PersianDateHelper.IsPersianDate(persianDate);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsPersianDate_ReturnsFalse_ForGregorianDate()
    {
        // Arrange
        var gregorianDate = "2024/03/15";

        // Act
        var result = PersianDateHelper.IsPersianDate(gregorianDate);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsPersianDate_ReturnsFalse_ForYearBelow1300()
    {
        // Arrange
        var date = "1299/03/15";

        // Act
        var result = PersianDateHelper.IsPersianDate(date);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsPersianDate_ReturnsFalse_ForYear2000OrAbove()
    {
        // Arrange
        var date = "2000/03/15";

        // Act
        var result = PersianDateHelper.IsPersianDate(date);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsPersianDate_ReturnsFalse_WhenInputIsNull()
    {
        // Arrange
        string? date = null;

        // Act
        var result = PersianDateHelper.IsPersianDate(date);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsPersianDate_ReturnsFalse_WhenInputIsEmpty()
    {
        // Arrange
        var date = string.Empty;

        // Act
        var result = PersianDateHelper.IsPersianDate(date);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsPersianDate_ReturnsFalse_ForInvalidFormat()
    {
        // Arrange
        var date = "1403-03";

        // Act
        var result = PersianDateHelper.IsPersianDate(date);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsPersianDate_ReturnsFalse_ForNoSeparator()
    {
        // Arrange
        var date = "14030315";

        // Act
        var result = PersianDateHelper.IsPersianDate(date);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsPersianDate_HandlesWhitespaceInDateParts()
    {
        // Arrange
        var date = " 1403 / 03 / 15 ";

        // Act
        var result = PersianDateHelper.IsPersianDate(date);

        // Assert
        result.Should().BeTrue();
    }

    #endregion

    #region PersianToGregorian Tests

    [Fact]
    public void PersianToGregorian_ConvertsValidPersianDate()
    {
        // Arrange
        var persianDate = "1403/01/01";

        // Act
        var result = PersianDateHelper.PersianToGregorian(persianDate);

        // Assert
        result.Should().NotBeNull();
        result.Value.Year.Should().BeGreaterThan(2020);
    }

    [Fact]
    public void PersianToGregorian_ConvertsWithTime()
    {
        // Arrange
        var persianDate = "1403/01/01";
        var time = new TimeSpan(14, 30, 0);

        // Act
        var result = PersianDateHelper.PersianToGregorian(persianDate, time);

        // Assert
        result.Should().NotBeNull();
        result.Value.Hour.Should().Be(14);
        result.Value.Minute.Should().Be(30);
    }

    [Fact]
    public void PersianToGregorian_UsesMidnight_WhenTimeNotProvided()
    {
        // Arrange
        var persianDate = "1403/01/01";

        // Act
        var result = PersianDateHelper.PersianToGregorian(persianDate);

        // Assert
        result.Should().NotBeNull();
        result.Value.Hour.Should().Be(0);
        result.Value.Minute.Should().Be(0);
        result.Value.Second.Should().Be(0);
    }

    [Fact]
    public void PersianToGregorian_HandlesDashSeparator()
    {
        // Arrange
        var persianDate = "1403-01-01";

        // Act
        var result = PersianDateHelper.PersianToGregorian(persianDate);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void PersianToGregorian_HandlesPersianNumerals()
    {
        // Arrange
        var persianDate = "۱۴۰۳/۰۱/۰۱";

        // Act
        var result = PersianDateHelper.PersianToGregorian(persianDate);

        // Assert
        result.Should().NotBeNull();
    }

    [Fact]
    public void PersianToGregorian_ReturnsNull_WhenInputIsNull()
    {
        // Arrange
        string? persianDate = null;

        // Act
        var result = PersianDateHelper.PersianToGregorian(persianDate);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void PersianToGregorian_ReturnsNull_WhenInputIsEmpty()
    {
        // Arrange
        var persianDate = string.Empty;

        // Act
        var result = PersianDateHelper.PersianToGregorian(persianDate);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void PersianToGregorian_ReturnsNull_ForInvalidFormat()
    {
        // Arrange
        var persianDate = "1403-01";

        // Act
        var result = PersianDateHelper.PersianToGregorian(persianDate);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void PersianToGregorian_ReturnsNull_ForYearOutOfRange()
    {
        // Arrange
        var persianDate = "1299/01/01";

        // Act
        var result = PersianDateHelper.PersianToGregorian(persianDate);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void PersianToGregorian_ReturnsNull_ForYearAbove1500()
    {
        // Arrange
        var persianDate = "1501/01/01";

        // Act
        var result = PersianDateHelper.PersianToGregorian(persianDate);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void PersianToGregorian_ReturnsNull_ForInvalidMonth()
    {
        // Arrange
        var persianDate = "1403/13/01";

        // Act
        var result = PersianDateHelper.PersianToGregorian(persianDate);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void PersianToGregorian_ReturnsNull_ForInvalidDay()
    {
        // Arrange
        var persianDate = "1403/01/32";

        // Act
        var result = PersianDateHelper.PersianToGregorian(persianDate);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void PersianToGregorian_ReturnsNull_ForNonNumericParts()
    {
        // Arrange
        var persianDate = "1403/ab/01";

        // Act
        var result = PersianDateHelper.PersianToGregorian(persianDate);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void PersianToGregorian_HandlesWhitespaceInDateParts()
    {
        // Arrange
        var persianDate = " 1403 / 01 / 01 ";

        // Act
        var result = PersianDateHelper.PersianToGregorian(persianDate);

        // Assert
        result.Should().NotBeNull();
    }

    #endregion

    #region EnsureGregorianDate Tests

    [Fact]
    public void EnsureGregorianDate_ReturnsOriginalDateTime_WhenOriginalStringIsNull()
    {
        // Arrange
        var dateTime = new DateTime(2024, 3, 15);

        // Act
        var result = PersianDateHelper.EnsureGregorianDate(dateTime, null);

        // Assert
        result.Should().Be(dateTime);
    }

    [Fact]
    public void EnsureGregorianDate_ReturnsOriginalDateTime_WhenOriginalStringIsNotPersian()
    {
        // Arrange
        var dateTime = new DateTime(2024, 3, 15);
        var originalString = "2024/03/15";

        // Act
        var result = PersianDateHelper.EnsureGregorianDate(dateTime, originalString);

        // Assert
        result.Should().Be(dateTime);
    }

    [Fact]
    public void EnsureGregorianDate_ConvertsPersianDate_WhenOriginalStringIsPersian()
    {
        // Arrange
        var dateTime = new DateTime(2024, 3, 15, 14, 30, 0);
        var persianString = "1403/01/01";

        // Act
        var result = PersianDateHelper.EnsureGregorianDate(dateTime, persianString);

        // Assert
        result.Should().NotBe(dateTime);
        result.Year.Should().BeGreaterThan(2020);
        result.Hour.Should().Be(14);
        result.Minute.Should().Be(30);
    }

    [Fact]
    public void EnsureGregorianDate_PreservesTime_WhenConvertingPersianDate()
    {
        // Arrange
        var dateTime = new DateTime(2024, 3, 15, 10, 15, 30);
        var persianString = "1403/06/20";

        // Act
        var result = PersianDateHelper.EnsureGregorianDate(dateTime, persianString);

        // Assert
        result.Hour.Should().Be(10);
        result.Minute.Should().Be(15);
        result.Second.Should().Be(30);
    }

    [Fact]
    public void EnsureGregorianDate_ReturnsOriginalDateTime_WhenPersianConversionFails()
    {
        // Arrange
        var dateTime = new DateTime(2024, 3, 15);
        var invalidPersianString = "1403/13/32";

        // Act
        var result = PersianDateHelper.EnsureGregorianDate(dateTime, invalidPersianString);

        // Assert
        result.Should().Be(dateTime);
    }

    #endregion

    #region GregorianToPersian Tests

    [Fact]
    public void GregorianToPersian_ConvertsValidDateTime()
    {
        // Arrange
        var dateTime = new DateTime(2024, 3, 20);

        // Act
        var result = PersianDateHelper.GregorianToPersian(dateTime);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().MatchRegex(@"\d{4}/\d{2}/\d{2}");
    }

    [Fact]
    public void GregorianToPersian_UsesDefaultFormat()
    {
        // Arrange
        var dateTime = new DateTime(2024, 3, 20);

        // Act
        var result = PersianDateHelper.GregorianToPersian(dateTime);

        // Assert
        result.Should().MatchRegex(@"\d{4}/\d{2}/\d{2}");
    }

    [Fact]
    public void GregorianToPersian_UsesCustomFormat()
    {
        // Arrange
        var dateTime = new DateTime(2024, 3, 20);
        var format = "yyyy-MM-dd";

        // Act
        var result = PersianDateHelper.GregorianToPersian(dateTime, format);

        // Assert
        result.Should().MatchRegex(@"\d{4}-\d{2}-\d{2}");
    }

    [Fact]
    public void GregorianToPersian_HandlesYearFormat()
    {
        // Arrange
        var dateTime = new DateTime(2024, 3, 20);
        var format = "yy/MM/dd";

        // Act
        var result = PersianDateHelper.GregorianToPersian(dateTime, format);

        // Assert
        result.Should().MatchRegex(@"\d{2}/\d{2}/\d{2}");
    }

    [Fact]
    public void GregorianToPersian_HandlesSingleDigitMonthAndDay()
    {
        // Arrange
        var dateTime = new DateTime(2024, 3, 5);
        var format = "yyyy/M/d";

        // Act
        var result = PersianDateHelper.GregorianToPersian(dateTime, format);

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().Contain("/");
    }

    [Fact]
    public void GregorianToPersian_ConvertsLeapYearDate()
    {
        // Arrange
        var dateTime = new DateTime(2024, 2, 29);

        // Act
        var result = PersianDateHelper.GregorianToPersian(dateTime);

        // Assert
        result.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void GregorianToPersian_ConvertsYearBoundary()
    {
        // Arrange
        var dateTime = new DateTime(2024, 1, 1);

        // Act
        var result = PersianDateHelper.GregorianToPersian(dateTime);

        // Assert
        result.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void GregorianToPersian_ConvertsEndOfYear()
    {
        // Arrange
        var dateTime = new DateTime(2024, 12, 31);

        // Act
        var result = PersianDateHelper.GregorianToPersian(dateTime);

        // Assert
        result.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void GregorianToPersian_RoundTripConversion()
    {
        // Arrange
        var originalPersianDate = "1403/01/01";
        var gregorianDate = PersianDateHelper.PersianToGregorian(originalPersianDate);

        // Act
        var result = PersianDateHelper.GregorianToPersian(gregorianDate!.Value);

        // Assert
        result.Should().Be("1403/01/01");
    }

    #endregion
}

