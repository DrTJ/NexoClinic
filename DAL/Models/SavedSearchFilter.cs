using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

[Table("SavedSearchFilters", Schema = "dbo")]
public partial class SavedSearchFilter
{
    [Key]
    public int SavedSearchFilterId { get; set; }

    [StringLength(100)]
    public string FilterName { get; set; } = null!;

    [StringLength(50)]
    public string EntityType { get; set; } = null!;

    public string FilterCriteria { get; set; } = null!;

    public long CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; }

    public bool IsActive { get; set; }
}
