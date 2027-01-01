using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("DocumentTypes", Schema = "dbo")]
[Index("IsActive", "TypeName", Name = "IX_DocumentTypes_IsActive")]
public partial class DocumentType
{
    [Key]
    public int DocumentTypeId { get; set; }

    [StringLength(100)]
    public string TypeName { get; set; } = null!;

    [StringLength(500)]
    public string? Description { get; set; }

    [StringLength(500)]
    public string? AllowedExtensions { get; set; }

    public int MaxFileSizeMB { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? CreatedBy { get; set; }

    public int? UpdatedBy { get; set; }

    [InverseProperty("DocumentType")]
    public virtual ICollection<PatientDocument> PatientDocuments { get; set; } = new List<PatientDocument>();
}
