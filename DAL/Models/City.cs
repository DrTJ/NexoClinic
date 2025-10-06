using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("Cities", Schema = "dbo")]
public partial class City
{
    [Key]
    public int CityId { get; set; }

    [StringLength(100)]
    public string CityName { get; set; } = null!;

    public int StateId { get; set; }

    [StringLength(10)]
    public string? PostalCode { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    [ForeignKey("StateId")]
    [InverseProperty("Cities")]
    public virtual State State { get; set; } = null!;

    [InverseProperty("City")]
    public virtual ICollection<Patient> Patients { get; set; } = new List<Patient>();
}
