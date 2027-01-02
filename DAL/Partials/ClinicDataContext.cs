namespace RoyaClinic.DAL.Models;

public partial class ClinicDataContext
{
}

// To re-scaffold, run from the DAL directory. Never paste a real connection string into source:
// keep it in an environment variable. --no-onconfiguring stops EF writing it into ClinicDataContext.
// dotnet tool update --global dotnet-ef
// dotnet ef dbcontext scaffold "$CLINIC_DB" Microsoft.EntityFrameworkCore.SqlServer --output-dir Models --context ClinicDataContext --data-annotations --use-database-names --no-onconfiguring --force
