using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using RoyaClinic.DAL.Models;

namespace RoyaClinic.Website.Services
{
    public class FileStorageService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<FileStorageService> _logger;
        private readonly ClinicDataContext _context;

        // Storage configuration
        private readonly string _storagePath;
        private readonly string _baseUrl;
        private readonly long _maxFileSizeBytes;
        private readonly string[] _allowedExtensions;

        public FileStorageService(
            IConfiguration configuration,
            ILogger<FileStorageService> logger,
            ClinicDataContext context)
        {
            _configuration = configuration;
            _logger = logger;
            _context = context;

            // Get configuration values with defaults
            _storagePath = _configuration["FileStorage:LocalPath"] ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "documents");
            _baseUrl = _configuration["FileStorage:BaseUrl"] ?? "/uploads/documents";
            _maxFileSizeBytes = long.Parse(_configuration["FileStorage:MaxFileSizeBytes"] ?? "10485760"); // 10MB default
            _allowedExtensions = (_configuration["FileStorage:AllowedExtensions"] ?? ".pdf,.jpg,.jpeg,.png,.doc,.docx,.xls,.xlsx,.txt,.dcm,.avi,.mp4")
                .Split(',')
                .Select(ext => ext.Trim().ToLower())
                .ToArray();

            // Ensure storage directory exists
            EnsureStorageDirectoryExists();
        }

        /// <summary>
        /// Uploads a file and returns the storage result
        /// </summary>
        public async Task<FileUploadResult> UploadFileAsync(
            IFormFile file,
            long patientId,
            int documentTypeId,
            string? description = null,
            string? tags = null,
            bool isConfidential = false)
        {
            try
            {
                // Validate file
                var validationResult = ValidateFile(file, documentTypeId);
                if (!validationResult.IsValid)
                {
                    return FileUploadResult.Failure(validationResult.ErrorMessage);
                }

                // Generate unique filename
                var fileName = GenerateUniqueFileName(file.FileName, patientId);
                var filePath = GetFilePath(fileName);

                // Ensure directory exists
                var directory = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // Save file to disk
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                // Create relative URL for web access
                var relativeUrl = GetRelativeUrl(fileName);

                var result = new FileUploadResult
                {
                    Succeeded = true,
                    FileName = fileName,
                    OriginalFileName = file.FileName,
                    FilePath = relativeUrl, // Store relative URL for web access
                    PhysicalPath = filePath, // Store physical path for file operations
                    FileSize = file.Length,
                    MimeType = GetMimeType(file.FileName),
                    Description = description,
                    Tags = tags,
                    IsConfidential = isConfidential
                };

                _logger.LogInformation("File uploaded successfully: {FileName} for patient {PatientId}", fileName, patientId);
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading file for patient {PatientId}", patientId);
                return FileUploadResult.Failure($"خطا در آپلود فایل: {ex.Message}");
            }
        }

        /// <summary>
        /// Deletes a file from storage
        /// </summary>
        public async Task<bool> DeleteFileAsync(string fileName)
        {
            try
            {
                var filePath = GetFilePath(fileName);
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                    _logger.LogInformation("File deleted successfully: {FileName}", fileName);
                    return true;
                }

                _logger.LogWarning("File not found for deletion: {FileName}", fileName);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting file {FileName}: {Message}", fileName, ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Generates a secure download URL for a file
        /// </summary>
        public string GenerateSecureDownloadUrl(string fileName, int? patientId = null, TimeSpan? expiration = null)
        {
            // For now, return the direct URL
            // In production, you might want to generate signed URLs or temporary access tokens
            return GetRelativeUrl(fileName);
        }

        /// <summary>
        /// Checks if a file exists
        /// </summary>
        public bool FileExists(string fileName)
        {
            var filePath = GetFilePath(fileName);
            return File.Exists(filePath);
        }

        /// <summary>
        /// Gets file information
        /// </summary>
        public FileInfo? GetFileInfo(string fileName)
        {
            var filePath = GetFilePath(fileName);
            return File.Exists(filePath) ? new FileInfo(filePath) : null;
        }

        /// <summary>
        /// Validates a file before upload
        /// </summary>
        private FileValidationResult ValidateFile(IFormFile file, int documentTypeId)
        {
            // Check if file is provided
            if (file == null || file.Length == 0)
            {
                return FileValidationResult.Invalid("فایل انتخاب نشده است.");
            }

            // Check file size
            if (file.Length > _maxFileSizeBytes)
            {
                var maxSizeMB = _maxFileSizeBytes / (1024 * 1024);
                return FileValidationResult.Invalid($"حجم فایل نمی‌تواند بیش از {maxSizeMB} مگابایت باشد.");
            }

            // Get allowed extensions for document type
            var allowedExtensions = GetAllowedExtensionsForDocumentType(documentTypeId);
            var fileExtension = Path.GetExtension(file.FileName).ToLower();

            if (!allowedExtensions.Contains(fileExtension))
            {
                return FileValidationResult.Invalid($"نوع فایل مجاز نیست. انواع مجاز: {string.Join(", ", allowedExtensions)}");
            }

            // Additional security checks
            if (file.FileName.Contains("..") || file.FileName.Contains("/") || file.FileName.Contains("\\"))
            {
                return FileValidationResult.Invalid("نام فایل نامعتبر است.");
            }

            return FileValidationResult.Valid();
        }

        /// <summary>
        /// Gets allowed extensions for a document type
        /// </summary>
        private string[] GetAllowedExtensionsForDocumentType(int documentTypeId)
        {
            var documentType = _context.DocumentTypes.Find(documentTypeId);
            if (documentType != null && !string.IsNullOrEmpty(documentType.AllowedExtensions))
            {
                return documentType.AllowedExtensions
                    .Split(',')
                    .Select(ext => ext.Trim().ToLower())
                    .ToArray();
            }

            // Return default allowed extensions
            return _allowedExtensions;
        }

        /// <summary>
        /// Generates a unique filename for the uploaded file
        /// </summary>
        private string GenerateUniqueFileName(string originalFileName, long patientId)
        {
            var extension = Path.GetExtension(originalFileName);
            var timestamp = DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
            var randomPart = GenerateRandomString(8);
            var patientPart = patientId.ToString("D8"); // 8-digit patient ID

            return $"{patientPart}_{timestamp}_{randomPart}{extension}";
        }

        /// <summary>
        /// Generates a random string
        /// </summary>
        private string GenerateRandomString(int length)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            var random = new Random();
            return new string(Enumerable.Repeat(chars, length)
                .Select(s => s[random.Next(s.Length)]).ToArray());
        }

        /// <summary>
        /// Gets the physical file path
        /// </summary>
        private string GetFilePath(string fileName)
        {
            return Path.Combine(_storagePath, fileName);
        }

        /// <summary>
        /// Gets the relative URL for web access
        /// </summary>
        private string GetRelativeUrl(string fileName)
        {
            return $"{_baseUrl}/{fileName}";
        }

        /// <summary>
        /// Gets MIME type from file extension
        /// </summary>
        private string GetMimeType(string fileName)
        {
            var extension = Path.GetExtension(fileName).ToLower();
            return extension switch
            {
                ".pdf" => "application/pdf",
                ".doc" => "application/msword",
                ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                ".xls" => "application/vnd.ms-excel",
                ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                ".txt" => "text/plain",
                ".jpg" => "image/jpeg",
                ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".dcm" => "application/dicom",
                ".avi" => "video/x-msvideo",
                ".mp4" => "video/mp4",
                _ => "application/octet-stream"
            };
        }

        /// <summary>
        /// Ensures the storage directory exists
        /// </summary>
        private void EnsureStorageDirectoryExists()
        {
            try
            {
                if (!Directory.Exists(_storagePath))
                {
                    Directory.CreateDirectory(_storagePath);
                    _logger.LogInformation("Created storage directory: {Path}", _storagePath);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating storage directory: {Path}", _storagePath);
                throw;
            }
        }

        /// <summary>
        /// Cleans up old temporary files (can be called by background service)
        /// </summary>
        public async Task CleanupOldFilesAsync(int daysOld = 30)
        {
            try
            {
                var cutoffDate = DateTime.UtcNow.AddDays(-daysOld);
                var tempDirectory = Path.Combine(_storagePath, "temp");

                if (Directory.Exists(tempDirectory))
                {
                    var oldFiles = Directory.GetFiles(tempDirectory)
                        .Where(file => File.GetCreationTimeUtc(file) < cutoffDate);

                    foreach (var file in oldFiles)
                    {
                        try
                        {
                            File.Delete(file);
                            _logger.LogInformation("Cleaned up old temp file: {File}", Path.GetFileName(file));
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Error cleaning up temp file: {File}", Path.GetFileName(file));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during file cleanup");
            }
        }
    }

    /// <summary>
    /// Result class for file upload operations
    /// </summary>
    public class FileUploadResult
    {
        public bool Succeeded { get; set; }
        public string? FileName { get; set; }
        public string? OriginalFileName { get; set; }
        public string? FilePath { get; set; } // Relative URL
        public string? PhysicalPath { get; set; } // Physical path
        public long FileSize { get; set; }
        public string? MimeType { get; set; }
        public string? Description { get; set; }
        public string? Tags { get; set; }
        public bool IsConfidential { get; set; }
        public string? ErrorMessage { get; set; }

        public static FileUploadResult Success(string fileName, string originalFileName, string filePath,
            string physicalPath, long fileSize, string mimeType, string? description = null,
            string? tags = null, bool isConfidential = false)
        {
            return new FileUploadResult
            {
                Succeeded = true,
                FileName = fileName,
                OriginalFileName = originalFileName,
                FilePath = filePath,
                PhysicalPath = physicalPath,
                FileSize = fileSize,
                MimeType = mimeType,
                Description = description,
                Tags = tags,
                IsConfidential = isConfidential
            };
        }

        public static FileUploadResult Failure(string errorMessage)
        {
            return new FileUploadResult
            {
                Succeeded = false,
                ErrorMessage = errorMessage
            };
        }
    }

    /// <summary>
    /// Result class for file validation
    /// </summary>
    internal class FileValidationResult
    {
        public bool IsValid { get; private set; }
        public string? ErrorMessage { get; private set; }

        public static FileValidationResult Valid()
        {
            return new FileValidationResult { IsValid = true };
        }

        public static FileValidationResult Invalid(string errorMessage)
        {
            return new FileValidationResult { IsValid = false, ErrorMessage = errorMessage };
        }
    }
}
