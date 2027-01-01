using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("States", Schema = "dbo")]
[Index("StateName", Name = "IX_States_StateName")]
public partial class State
{
    [Key]
    public int StateId { get; set; }

    [StringLength(100)]
    public string StateName { get; set; } = null!;

    [StringLength(10)]
    public string? StateCode { get; set; }

    [StringLength(100)]
    public string? Country { get; set; }

    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    [InverseProperty("State")]
    public virtual ICollection<City> Cities { get; set; } = new List<City>();

    [InverseProperty("State")]
    public virtual ICollection<Patient> Patients { get; set; } = new List<Patient>();
}
