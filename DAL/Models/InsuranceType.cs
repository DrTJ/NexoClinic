using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("InsuranceTypes", Schema = "dbo")]
public partial class InsuranceType
{
    [Key]
    public int InsuranceTypeId { get; set; }

    [StringLength(100)]
    public string InsuranceTypeTitle { get; set; } = null!;

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    [InverseProperty("InsuranceType")]
    public virtual ICollection<Insurance> Insurances { get; set; } = new List<Insurance>();
}
