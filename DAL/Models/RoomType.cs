using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("RoomTypes", Schema = "dbo")]
public partial class RoomType
{
    [Key]
    public int RoomTypeId { get; set; }

    [StringLength(50)]
    public string RoomTypeTitle { get; set; } = null!;

    [InverseProperty("RoomType")]
    public virtual ICollection<Room> Rooms { get; set; } = new List<Room>();
}
