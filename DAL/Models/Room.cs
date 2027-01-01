using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("Rooms", Schema = "dbo")]
public partial class Room
{
    [Key]
    public long RoomId { get; set; }

    public long DepartmentId { get; set; }

    [StringLength(50)]
    public string? RoomCode { get; set; }

    [StringLength(50)]
    public string RoomTitle { get; set; } = null!;

    public int RoomTypeId { get; set; }

    [StringLength(100)]
    public string Address { get; set; } = null!;

    public bool IsActive { get; set; }

    public long? DefaultServiceId { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? DefaultServiceUpdatedAt { get; set; }

    public long? DefaultServiceUpdatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? CreatedAt { get; set; }

    public long? CreatedBy { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? UpdatedAt { get; set; }

    public long? UpdatedBy { get; set; }

    public long? ResponsibleEmployeeId { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? ResponsibleEmployeeUpdatedAt { get; set; }

    public long? ResponsibleEmployeeUpdatedBy { get; set; }

    // Navigation Properties
    [ForeignKey("DepartmentId")]
    [InverseProperty("Rooms")]
    public virtual Department Department { get; set; } = null!;

    [ForeignKey("RoomTypeId")]
    [InverseProperty("Rooms")]
    public virtual RoomType RoomType { get; set; } = null!;

    [InverseProperty("Room")]
    public virtual ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    [InverseProperty("Room")]
    public virtual ICollection<Visit> Visits { get; set; } = new List<Visit>();

    [ForeignKey("RoomId")]
    [InverseProperty("Rooms")]
    public virtual ICollection<Service> Services { get; set; } = new List<Service>();
}
