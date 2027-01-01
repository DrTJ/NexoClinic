using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace RoyaClinic.Website.Models
{
    public class PatientDocumentListViewModel
    {
        public long PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public System.Collections.Generic.List<PatientDocumentViewModel> Documents { get; set; } = new();
    }

    public class PatientDocumentViewModel
    {
        public long PatientDocumentId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string OriginalFileName { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public string MimeType { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Tags { get; set; }
        public bool IsConfidential { get; set; }
        public string DocumentTypeName { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
        public string UploadedByName { get; set; } = string.Empty;
        public int AccessCount { get; set; }

        // Computed properties
        public string FormattedFileSize => FormatFileSize(FileSize);
        public string FileIcon => GetFileIcon(MimeType);

        public static string FormatFileSize(long bytes)
        {
            const int scale = 1024;
            string[] orders = { "GB", "MB", "KB", "Bytes" };
            var maxOrder = orders.Length - 1;
            var order = 0;
            var scaledBytes = (double)bytes;

            while (scaledBytes >= scale && order < maxOrder)
            {
                scaledBytes /= scale;
                order++;
            }

            return $"{scaledBytes:0.##} {orders[order]}";
        }

        private string GetFileIcon(string mimeType)
        {
            return mimeType.ToLower() switch
            {
                var mt when mt.Contains("pdf") => "fas fa-file-pdf text-danger",
                var mt when mt.Contains("word") || mt.Contains("document") => "fas fa-file-word text-primary",
                var mt when mt.Contains("excel") || mt.Contains("spreadsheet") => "fas fa-file-excel text-success",
                var mt when mt.Contains("image") => "fas fa-file-image text-warning",
                var mt when mt.Contains("video") => "fas fa-file-video text-info",
                _ => "fas fa-file text-secondary"
            };
        }
    }

    public class PatientDocumentUploadViewModel
    {
        public long PatientId { get; set; }

        [Required(ErrorMessage = "نوع سند الزامی است.")]
        [Display(Name = "نوع سند")]
        public int DocumentTypeId { get; set; }

        [Required(ErrorMessage = "فایل الزامی است.")]
        [Display(Name = "فایل")]
        public IFormFile File { get; set; } = null!;

        [StringLength(500, ErrorMessage = "توضیحات نمی‌تواند بیش از 500 کاراکتر باشد.")]
        [Display(Name = "توضیحات")]
        public string? Description { get; set; }

        [StringLength(500, ErrorMessage = "برچسب‌ها نمی‌تواند بیش از 500 کاراکتر باشد.")]
        [Display(Name = "برچسب‌ها")]
        public string? Tags { get; set; }

        [Display(Name = "محرمانه")]
        public bool IsConfidential { get; set; }
    }

    public class PatientDocumentPreviewViewModel
    {
        public long PatientDocumentId { get; set; }
        public string OriginalFileName { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public string MimeType { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string DocumentTypeName { get; set; } = string.Empty;
        public DateTime UploadedAt { get; set; }
        public string FileUrl { get; set; } = string.Empty;

        public string FormattedFileSize => FormatFileSize(FileSize);
        public bool IsImage => MimeType.StartsWith("image/");
        public bool IsPdf => MimeType == "application/pdf";

        private string FormatFileSize(long bytes)
        {
            const int scale = 1024;
            string[] orders = { "GB", "MB", "KB", "Bytes" };
            var maxOrder = orders.Length - 1;
            var order = 0;
            var scaledBytes = (double)bytes;

            while (scaledBytes >= scale && order < maxOrder)
            {
                scaledBytes /= scale;
                order++;
            }

            return $"{scaledBytes:0.##} {orders[order]}";
        }
    }

    public class PatientDocumentDetailViewModel
    {
        public long PatientDocumentId { get; set; }
        public long PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public string DocumentTypeName { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public string OriginalFileName { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public string MimeType { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Tags { get; set; }
        public bool IsConfidential { get; set; }
        public DateTime UploadedAt { get; set; }
        public string UploadedByName { get; set; } = string.Empty;
        public DateTime? LastAccessedAt { get; set; }
        public int AccessCount { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }
        public string? DeletedByName { get; set; }

        public string FormattedFileSize => FormatFileSize(FileSize);
        public string FileIcon => GetFileIcon(MimeType);

        private string FormatFileSize(long bytes)
        {
            const int scale = 1024;
            string[] orders = { "GB", "MB", "KB", "Bytes" };
            var maxOrder = orders.Length - 1;
            var order = 0;
            var scaledBytes = (double)bytes;

            while (scaledBytes >= scale && order < maxOrder)
            {
                scaledBytes /= scale;
                order++;
            }

            return $"{scaledBytes:0.##} {orders[order]}";
        }

        private string GetFileIcon(string mimeType)
        {
            return mimeType.ToLower() switch
            {
                var mt when mt.Contains("pdf") => "fas fa-file-pdf text-danger",
                var mt when mt.Contains("word") || mt.Contains("document") => "fas fa-file-word text-primary",
                var mt when mt.Contains("excel") || mt.Contains("spreadsheet") => "fas fa-file-excel text-success",
                var mt when mt.Contains("image") => "fas fa-file-image text-warning",
                var mt when mt.Contains("video") => "fas fa-file-video text-info",
                _ => "fas fa-file text-secondary"
            };
        }
    }
}
