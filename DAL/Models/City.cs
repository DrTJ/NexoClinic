using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("Cities", Schema = "dbo")]
[Index("CityName", Name = "IX_Cities_CityName")]
[Index("StateId", Name = "IX_Cities_StateId")]
public partial class City
{
    [Key]
    public int CityId { get; set; }

    [StringLength(100)]
    public string CityName { get; set; } = null!;

    public int StateId { get; set; }

    [StringLength(10)]
    public string? PostalCode { get; set; }

    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    [InverseProperty("City")]
    public virtual ICollection<Patient> Patients { get; set; } = new List<Patient>();

    [ForeignKey("StateId")]
    [InverseProperty("Cities")]
    public virtual State State { get; set; } = null!;
}
