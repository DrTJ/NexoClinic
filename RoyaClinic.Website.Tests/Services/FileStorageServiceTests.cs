using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Tests.TestHelpers;
using System.IO;
using Xunit;

namespace RoyaClinic.Website.Tests.Services;

public class FileStorageServiceTests : IDisposable
{
    private readonly ClinicDataContext _context;
    private readonly Mock<IConfiguration> _mockConfiguration;
    private readonly Mock<ILogger<FileStorageService>> _mockLogger;
    private readonly FileStorageService _service;
    private readonly string _testStoragePath;

    public FileStorageServiceTests()
    {
        _context = DbContextFactory.CreateSeededContext();
        _mockConfiguration = new Mock<IConfiguration>();
        _mockLogger = new Mock<ILogger<FileStorageService>>();
        _testStoragePath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

        _mockConfiguration.Setup(c => c["FileStorage:LocalPath"]).Returns(_testStoragePath);
        _mockConfiguration.Setup(c => c["FileStorage:BaseUrl"]).Returns("/uploads/documents");
        _mockConfiguration.Setup(c => c["FileStorage:MaxFileSizeBytes"]).Returns("10485760");
        _mockConfiguration.Setup(c => c["FileStorage:AllowedExtensions"]).Returns(".pdf,.jpg,.jpeg,.png");

        _service = new FileStorageService(_mockConfiguration.Object, _mockLogger.Object, _context);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testStoragePath))
        {
            Directory.Delete(_testStoragePath, true);
        }
        _context?.Dispose();
    }

    #region UploadFileAsync Tests

    [Fact]
    public async Task UploadFileAsync_ReturnsSuccess_WhenFileIsValid()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var documentType = new DocumentType
        {
            DocumentTypeId = 1,
            TypeName = "Test",
            AllowedExtensions = ".pdf,.jpg",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        _context.DocumentTypes.Add(documentType);
        await _context.SaveChangesAsync();

        var file = CreateMockFormFile("test.pdf", "application/pdf", 1024);

        // Act
        var result = await _service.UploadFileAsync(file, patient.PatientId, documentType.DocumentTypeId);

        // Assert
        result.Succeeded.Should().BeTrue();
        result.FileName.Should().NotBeNullOrEmpty();
        result.OriginalFileName.Should().Be("test.pdf");
    }

    [Fact]
    public async Task UploadFileAsync_ReturnsFailure_WhenFileIsTooLarge()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var documentType = new DocumentType
        {
            DocumentTypeId = 1,
            DocumentTypeName = "Test",
            AllowedExtensions = ".pdf"
        };
        _context.DocumentTypes.Add(documentType);
        await _context.SaveChangesAsync();

        var file = CreateMockFormFile("test.pdf", "application/pdf", 20 * 1024 * 1024); // 20MB

        // Act
        var result = await _service.UploadFileAsync(file, patient.PatientId, documentType.DocumentTypeId);

        // Assert
        result.Succeeded.Should().BeFalse();
        result.ErrorMessage.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task UploadFileAsync_ReturnsFailure_WhenFileExtensionNotAllowed()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var documentType = new DocumentType
        {
            DocumentTypeId = 1,
            DocumentTypeName = "Test",
            AllowedExtensions = ".pdf"
        };
        _context.DocumentTypes.Add(documentType);
        await _context.SaveChangesAsync();

        var file = CreateMockFormFile("test.exe", "application/x-msdownload", 1024);

        // Act
        var result = await _service.UploadFileAsync(file, patient.PatientId, documentType.DocumentTypeId);

        // Assert
        result.Succeeded.Should().BeFalse();
        result.ErrorMessage.Should().NotBeNullOrEmpty();
    }

    #endregion

    #region DeleteFileAsync Tests

    [Fact]
    public async Task DeleteFileAsync_ReturnsTrue_WhenFileExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var documentType = new DocumentType
        {
            DocumentTypeId = 1,
            DocumentTypeName = "Test",
            AllowedExtensions = ".pdf"
        };
        _context.DocumentTypes.Add(documentType);
        await _context.SaveChangesAsync();

        var file = CreateMockFormFile("test.pdf", "application/pdf", 1024);
        var uploadResult = await _service.UploadFileAsync(file, patient.PatientId, documentType.DocumentTypeId);
        uploadResult.Succeeded.Should().BeTrue();

        // Act
        var result = await _service.DeleteFileAsync(uploadResult.FileName!);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteFileAsync_ReturnsFalse_WhenFileDoesNotExist()
    {
        // Act
        var result = await _service.DeleteFileAsync("nonexistent.pdf");

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region FileExists Tests

    [Fact]
    public async Task FileExists_ReturnsTrue_WhenFileExists()
    {
        // Arrange
        var patient = TestDataBuilder.CreatePatient();
        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        var documentType = new DocumentType
        {
            DocumentTypeId = 1,
            DocumentTypeName = "Test",
            AllowedExtensions = ".pdf"
        };
        _context.DocumentTypes.Add(documentType);
        await _context.SaveChangesAsync();

        var file = CreateMockFormFile("test.pdf", "application/pdf", 1024);
        var uploadResult = await _service.UploadFileAsync(file, patient.PatientId, documentType.DocumentTypeId);
        uploadResult.Succeeded.Should().BeTrue();

        // Act
        var result = _service.FileExists(uploadResult.FileName!);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void FileExists_ReturnsFalse_WhenFileDoesNotExist()
    {
        // Act
        var result = _service.FileExists("nonexistent.pdf");

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region GenerateSecureDownloadUrl Tests

    [Fact]
    public void GenerateSecureDownloadUrl_ReturnsUrl()
    {
        // Act
        var result = _service.GenerateSecureDownloadUrl("test.pdf");

        // Assert
        result.Should().NotBeNullOrEmpty();
        result.Should().Contain("test.pdf");
    }

    #endregion

    #region Helper Methods

    private IFormFile CreateMockFormFile(string fileName, string contentType, long length)
    {
        var fileMock = new Mock<IFormFile>();
        var ms = new MemoryStream();
        var writer = new StreamWriter(ms);
        writer.Write(new string('*', (int)length));
        writer.Flush();
        ms.Position = 0;

        fileMock.Setup(f => f.FileName).Returns(fileName);
        fileMock.Setup(f => f.ContentType).Returns(contentType);
        fileMock.Setup(f => f.Length).Returns(length);
        fileMock.Setup(f => f.OpenReadStream()).Returns(ms);
        fileMock.Setup(f => f.CopyToAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .Returns((Stream stream, CancellationToken token) => ms.CopyToAsync(stream, token));

        return fileMock.Object;
    }

    #endregion
}

