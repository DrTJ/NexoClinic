using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("Services", Schema = "dbo")]
[Index("Category", Name = "IX_Services_Category")]
[Index("IsActive", Name = "IX_Services_IsActive")]
[Index("Name", Name = "IX_Services_Name")]
public partial class Service
{
    [Key]
    public long ServiceId { get; set; }

    public long DepartmentId { get; set; }

    public long RoomId { get; set; }

    [StringLength(100)]
    public string Name { get; set; } = null!;

    [StringLength(500)]
    public string Description { get; set; } = null!;

    [Column(TypeName = "decimal(10, 2)")]
    public decimal Price { get; set; }

    public int Duration { get; set; }

    [StringLength(50)]
    public string Category { get; set; } = null!;

    public bool IsActive { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    public long CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    public bool IsDeleted { get; set; }

    [InverseProperty("Service")]
    public virtual ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    [InverseProperty("Service")]
    public virtual ICollection<Bill> Bills { get; set; } = new List<Bill>();

    [ForeignKey("DepartmentId")]
    [InverseProperty("Services")]
    public virtual Department Department { get; set; } = null!;

    [InverseProperty("Service")]
    public virtual ICollection<PatientVisitService> PatientVisitServices { get; set; } = new List<PatientVisitService>();

    [InverseProperty("Service")]
    public virtual ICollection<RecurringAvailability> RecurringAvailabilities { get; set; } = new List<RecurringAvailability>();

    [InverseProperty("Service")]
    public virtual ICollection<Waitlist> Waitlists { get; set; } = new List<Waitlist>();

    [ForeignKey("ServiceId")]
    [InverseProperty("Services")]
    public virtual ICollection<Room> Rooms { get; set; } = new List<Room>();
}
