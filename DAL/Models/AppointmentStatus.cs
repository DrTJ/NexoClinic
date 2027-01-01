using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("AppointmentStatus", Schema = "dbo")]
public partial class AppointmentStatus
{
    [Key]
    public int AppointmentStatusId { get; set; }

    [StringLength(50)]
    public string AppointmentStatusTitle { get; set; } = null!;

    [StringLength(50)]
    public string? AppointmentStatusTitle_En { get; set; }

    [InverseProperty("AppointmentStatus")]
    public virtual ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
