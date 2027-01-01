using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("PatientDocuments", Schema = "dbo")]
[Index("DocumentTypeId", "IsDeleted", Name = "IX_PatientDocuments_DocumentTypeId")]
[Index("PatientId", "IsDeleted", Name = "IX_PatientDocuments_PatientId")]
[Index("UploadedAt", "IsDeleted", Name = "IX_PatientDocuments_UploadedAt", IsDescending = new[] { true, false })]
public partial class PatientDocument
{
    [Key]
    public long PatientDocumentId { get; set; }

    public long PatientId { get; set; }

    public int DocumentTypeId { get; set; }

    [StringLength(255)]
    public string FileName { get; set; } = null!;

    [StringLength(255)]
    public string OriginalFileName { get; set; } = null!;

    [StringLength(1000)]
    public string FilePath { get; set; } = null!;

    public long FileSize { get; set; }

    [StringLength(100)]
    public string MimeType { get; set; } = null!;

    [StringLength(500)]
    public string? Description { get; set; }

    [StringLength(500)]
    public string? Tags { get; set; }

    public bool IsConfidential { get; set; }

    public int UploadedBy { get; set; }

    public DateTime UploadedAt { get; set; }

    public DateTime? LastAccessedAt { get; set; }

    public int AccessCount { get; set; }

    public bool IsDeleted { get; set; }

    public DateTime? DeletedAt { get; set; }

    public int? DeletedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    [ForeignKey("DocumentTypeId")]
    [InverseProperty("PatientDocuments")]
    public virtual DocumentType DocumentType { get; set; } = null!;

    [ForeignKey("PatientId")]
    [InverseProperty("PatientDocuments")]
    public virtual Patient Patient { get; set; } = null!;
}
