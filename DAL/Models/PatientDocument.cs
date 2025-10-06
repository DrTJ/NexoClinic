using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[PrimaryKey("PatientId", "DocumentId")]
[Table("PatientDocuments", Schema = "dbo")]
public partial class PatientDocument
{
    [Key]
    public int PatientId { get; set; }

    [Key]
    public int DocumentId { get; set; }

    [StringLength(100)]
    public string? Title { get; set; }

    [StringLength(500)]
    public string? DocumentFilePath { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    [ForeignKey("PatientId")]
    [InverseProperty("PatientDocuments")]
    public virtual Patient Patient { get; set; } = null!;
}
