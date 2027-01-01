using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("CommonCancellationReasons", Schema = "dbo")]
public partial class CommonCancellationReason
{
    [Key]
    public int CommonCancellationReasonId { get; set; }

    [StringLength(200)]
    public string CancellationReasonTitle { get; set; } = null!;
}
