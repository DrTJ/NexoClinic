using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("Genders", Schema = "dbo")]
public partial class Gender
{
    [Key]
    public int GenderId { get; set; }

    [StringLength(50)]
    public string GenderName { get; set; } = null!;

    [InverseProperty("Gender")]
    public virtual ICollection<Patient> Patients { get; set; } = new List<Patient>();
}
