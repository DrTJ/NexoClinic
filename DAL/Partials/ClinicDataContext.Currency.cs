using Microsoft.EntityFrameworkCore;

namespace RoyaClinic.DAL.Models;

public partial class ClinicDataContext
{
    public virtual DbSet<Currency> Currencies { get; set; }
}
